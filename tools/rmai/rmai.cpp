// Upscaler runtime for the remaster engine (ONNX Runtime; DirectML on Windows).
#include <algorithm>
#include <atomic>
#include <chrono>
#include <condition_variable>
#include <cstring>
#include <mutex>
#include <string>
#include <thread>
#include <vector>
#ifdef _WIN32
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#define RMAI_API __declspec(dllexport)
using NativeString = std::wstring;
#else
#include <dlfcn.h>
#define RMAI_API __attribute__((visibility("default")))
using NativeString = std::string;
#endif
#include "onnxruntime_c_api.h"

#undef IN
#undef OUT

namespace {

const int W = 320, H = 200, S = 4, OW = W * S, OH = H * S;
const int IN = W * H * 3, OUT = OW * OH * 4;

struct DmlOpts { int pref; unsigned filter; };
struct DmlApi {
	OrtStatus *(ORT_API_CALL *dml)(OrtSessionOptions *, int);
	void *dml1, *a, *b, *c;
	OrtStatus *(ORT_API_CALL *dml2)(OrtSessionOptions *, DmlOpts *);
};

NativeString native(const char *s) {
#ifdef _WIN32
	int n = MultiByteToWideChar(CP_UTF8, 0, s, -1, nullptr, 0);
	std::wstring w(n, 0);
	MultiByteToWideChar(CP_UTF8, 0, s, -1, &w[0], n);
	w.resize(n - 1);
	return w;
#else
	return NativeString(s ? s : "");
#endif
}

NativeString joinPath(const NativeString &dir, const char *name) {
#ifdef _WIN32
	return dir + L"\\" + native(name);
#else
	return dir + "/" + name;
#endif
}

const OrtApi *api = nullptr;
const DmlApi *dml = nullptr;
OrtEnv *env = nullptr;
std::string lastErr;

bool ok(OrtStatus *s) {
	if (!s) return true;
	lastErr = api->GetErrorMessage(s);
	api->ReleaseStatus(s);
	return false;
}

bool initOrt(const NativeString &dir) {
	if (api) return true;
#ifdef _WIN32
	LoadLibraryExW((dir + L"\\DirectML.dll").c_str(), nullptr, LOAD_WITH_ALTERED_SEARCH_PATH);
	HMODULE m = LoadLibraryExW((dir + L"\\onnxruntime.dll").c_str(), nullptr, LOAD_WITH_ALTERED_SEARCH_PATH);
	if (!m) { lastErr = "onnxruntime.dll load failed"; return false; }
	auto base = (const OrtApiBase *(ORT_API_CALL *)(void))GetProcAddress(m, "OrtGetApiBase");
#else
#ifdef __APPLE__
	void *m = dlopen((dir + "/libonnxruntime.dylib").c_str(), RTLD_NOW);
#else
	void *m = dlopen((dir + "/libonnxruntime.so").c_str(), RTLD_NOW);
#endif
	if (!m) { lastErr = dlerror() ? dlerror() : "libonnxruntime load failed"; return false; }
	auto base = (const OrtApiBase *(ORT_API_CALL *)(void))dlsym(m, "OrtGetApiBase");
#endif
	if (!base) return false;
	api = base()->GetApi(ORT_API_VERSION);
	if (!api) return false;
	if (!ok(api->CreateEnv(ORT_LOGGING_LEVEL_ERROR, "rmai", &env))) return false;
#ifdef _WIN32
	const void *p = nullptr;
	if (ok(api->GetExecutionProviderApi("DML", ORT_API_VERSION, &p))) dml = (const DmlApi *)p;
#endif
	return true;
}

struct Model {
	OrtSession *s = nullptr;
	OrtMemoryInfo *mi = nullptr;
	std::vector<float> in, out;
	OrtValue *iv = nullptr, *ov = nullptr;
	bool gpu = false;

	~Model() {
		if (iv) api->ReleaseValue(iv);
		if (ov) api->ReleaseValue(ov);
		if (mi) api->ReleaseMemoryInfo(mi);
		if (s) api->ReleaseSession(s);
	}

	bool load(const NativeString &path, bool useGpu) {
		OrtSessionOptions *o;
		if (!ok(api->CreateSessionOptions(&o))) return false;
		api->DisableMemPattern(o);
		api->SetSessionExecutionMode(o, ORT_SEQUENTIAL);
		api->SetSessionGraphOptimizationLevel(o, ORT_ENABLE_ALL);
#ifdef _WIN32
		if (useGpu && dml) {
			DmlOpts d{ 1, 1 };
			gpu = ok(dml->dml2(o, &d)) || ok(dml->dml(o, 0));
		}
#endif
		bool r = ok(api->CreateSession(env, path.c_str(), o, &s));
		api->ReleaseSessionOptions(o);
		if (!r) return false;
		in.resize(IN);
		out.resize(OW * OH * 3);
		int64_t is[4] = { 1, 3, H, W }, os[4] = { 1, 3, OH, OW };
		return ok(api->CreateCpuMemoryInfo(OrtArenaAllocator, OrtMemTypeDefault, &mi))
			&& ok(api->CreateTensorWithDataAsOrtValue(mi, in.data(), in.size() * 4, is, 4, ONNX_TENSOR_ELEMENT_DATA_TYPE_FLOAT, &iv))
			&& ok(api->CreateTensorWithDataAsOrtValue(mi, out.data(), out.size() * 4, os, 4, ONNX_TENSOR_ELEMENT_DATA_TYPE_FLOAT, &ov));
	}

	bool run(const unsigned char *rgb, unsigned char *rgba) {
		const int n = W * H;
		float *r = in.data(), *g = r + n, *b = g + n;
		for (int i = 0; i < n; ++i) {
			r[i] = rgb[i * 3] * (1 / 255.f);
			g[i] = rgb[i * 3 + 1] * (1 / 255.f);
			b[i] = rgb[i * 3 + 2] * (1 / 255.f);
		}
		const char *iname = "input", *oname = "output";
		if (!ok(api->Run(s, nullptr, &iname, &iv, 1, &oname, 1, &ov))) return false;
		const int m = OW * OH;
		const float *R = out.data(), *G = R + m, *B = G + m;
		for (int i = 0; i < m; ++i) {
			rgba[i * 4] = (unsigned char)(std::min(std::max(R[i], 0.f), 1.f) * 255.f + 0.5f);
			rgba[i * 4 + 1] = (unsigned char)(std::min(std::max(G[i], 0.f), 1.f) * 255.f + 0.5f);
			rgba[i * 4 + 2] = (unsigned char)(std::min(std::max(B[i], 0.f), 1.f) * 255.f + 0.5f);
			rgba[i * 4 + 3] = 255;
		}
		return true;
	}
};

double nowMs() {
	using namespace std::chrono;
	return duration<double, std::milli>(steady_clock::now().time_since_epoch()).count();
}

struct Ctx {
	NativeString dir;
	std::thread th;
	std::mutex mu;
	std::condition_variable cv, done;

	bool quit = false;
	std::string want, have;
	int gen = 0, resGen = -1;
	bool busy = false, pending = false, failed = false;
	std::vector<unsigned char> job = std::vector<unsigned char>(IN);
	std::vector<unsigned char> resIn = std::vector<unsigned char>(IN);
	std::vector<unsigned char> res = std::vector<unsigned char>(OUT);
	std::vector<unsigned char> shownIn = std::vector<unsigned char>(IN);
	int resSeq = 0, shownSeq = -1;
	double ms = 0;
	bool gpu = false;

	void loop() {
		Model *m = nullptr;
		std::string loaded;
		std::vector<unsigned char> in(IN), out(OUT);
		std::unique_lock<std::mutex> lk(mu);
		while (!quit) {
			cv.wait(lk, [&] { return quit || want != loaded || pending; });
			if (quit) break;
			if (want != loaded) {
				loaded = want;
				int g = gen;
				lk.unlock();
				delete m;
				m = nullptr;
				bool good = true;
				if (!loaded.empty()) {
					NativeString p = joinPath(dir, (loaded + ".onnx").c_str());
					m = new Model;
					good = m->load(p, true);
					if (!good) { delete m; m = new Model; good = m->load(p, false); }
					if (good) good = m->run(in.data(), out.data()); // warm up
					if (!good) { delete m; m = nullptr; }
				}
				lk.lock();
				if (g == gen) {
					have = loaded;
					failed = !good;
					gpu = m && m->gpu;
					ms = 0;
				}
				done.notify_all();
				continue;
			}
			pending = false;
			busy = true;
			if (!m) { busy = false; done.notify_all(); continue; }
			memcpy(in.data(), job.data(), IN);
			int g = gen;
			lk.unlock();
			double t = nowMs();
			bool good = m->run(in.data(), out.data());
			t = nowMs() - t;
			lk.lock();
			busy = pending;
			if (g == gen) {
				if (good) {
					memcpy(resIn.data(), in.data(), IN);
					res.swap(out);
					resGen = g;
					++resSeq;
					ms = ms > 0 ? ms * 0.7 + t * 0.3 : t;
				} else {
					failed = true;
				}
			}
			done.notify_all();
		}
		lk.unlock();
		delete m;
	}
};

} // namespace

extern "C" {

RMAI_API void *rmai_open(const char *dir) {
	NativeString d = native(dir);
	if (!initOrt(d)) return nullptr;
	Ctx *c = new Ctx;
	c->dir = d;
	c->th = std::thread([c] { c->loop(); });
	return c;
}

RMAI_API void rmai_close(void *h) {
	Ctx *c = (Ctx *)h;
	if (!c) return;
	{ std::lock_guard<std::mutex> l(c->mu); c->quit = true; }
	c->cv.notify_all();
	c->th.join();
	delete c;
}

RMAI_API void rmai_select(void *h, const char *id) {
	Ctx *c = (Ctx *)h;
	std::lock_guard<std::mutex> l(c->mu);
	std::string s = id ? id : "";
	if (s == c->want) return;
	c->want = s;
	++c->gen;
	c->failed = false;
	c->pending = false;
	c->busy = false;
	c->shownSeq = -1;
	c->cv.notify_all();
}

// Returns 1 when rgba holds a new image, 0 when unchanged, -1 when nothing is ready, -2 on failure.
RMAI_API int rmai_frame(void *h, const unsigned char *rgb, unsigned char *rgba) {
	Ctx *c = (Ctx *)h;
	std::unique_lock<std::mutex> l(c->mu);
	if (c->failed) return -2;
	if (c->want.empty() || c->have != c->want) return -1;
	bool haveRes = c->resGen == c->gen;
	bool stale = !haveRes || memcmp(c->resIn.data(), rgb, IN) != 0;
	if (stale) {
		memcpy(c->job.data(), rgb, IN);
		if (!c->busy) {
			c->busy = true;
			c->pending = true;
			c->cv.notify_all();
		} else {
			c->pending = true;
		}
		// Fast models: wait for this frame so nothing lags behind.
		if (c->ms > 0 && c->ms < 35) {
			int seq = c->resSeq;
			c->done.wait_for(l, std::chrono::milliseconds(45), [&] { return c->resSeq != seq || c->failed; });
			haveRes = c->resGen == c->gen;
			stale = !haveRes || memcmp(c->resIn.data(), rgb, IN) != 0;
			if (!stale && c->pending) {
				c->pending = false;
				c->busy = false;
			}
		}
	}
	if (c->failed) return -2;
	if (!haveRes) return -1;
	if (c->shownSeq == c->resSeq && memcmp(c->shownIn.data(), rgb, IN) == 0) return 0;
	c->shownSeq = c->resSeq;
	memcpy(c->shownIn.data(), rgb, IN);
	memcpy(rgba, c->res.data(), OUT);
	if (stale) {
		const unsigned char *o = c->resIn.data();
		for (int y = 0; y < H; ++y) {
			for (int x = 0; x < W; ++x) {
				int i = (y * W + x) * 3;
				if (o[i] == rgb[i] && o[i + 1] == rgb[i + 1] && o[i + 2] == rgb[i + 2]) continue;
				unsigned int px = rgb[i] | (rgb[i + 1] << 8) | (rgb[i + 2] << 16) | 0xFF000000u;
				for (int k = 0; k < S; ++k) {
					unsigned int *d = (unsigned int *)(rgba + ((y * S + k) * OW + x * S) * 4);
					d[0] = d[1] = d[2] = d[3] = px;
				}
			}
		}
	}
	return 1;
}

RMAI_API int rmai_busy(void *h) {
	Ctx *c = (Ctx *)h;
	std::lock_guard<std::mutex> l(c->mu);
	if (c->failed || c->want.empty()) return 0;
	return c->busy || c->pending || c->have != c->want || c->resGen != c->gen || c->shownSeq != c->resSeq;
}

RMAI_API double rmai_ms(void *h) {
	Ctx *c = (Ctx *)h;
	std::lock_guard<std::mutex> l(c->mu);
	return c->ms;
}

RMAI_API const char *rmai_error() { return lastErr.c_str(); }

// Blocking one-shot used for offline comparison renders.
RMAI_API void *rmai_model(const char *dir, const char *id) {
	NativeString d = native(dir);
	if (!initOrt(d)) return nullptr;
	Model *m = new Model;
	if (!m->load(joinPath(d, (std::string(id) + ".onnx").c_str()), true)) { delete m; return nullptr; }
	return m;
}

RMAI_API double rmai_run(void *m, const unsigned char *rgb, unsigned char *rgba) {
	double t = nowMs();
	return ((Model *)m)->run(rgb, rgba) ? nowMs() - t : -1;
}

RMAI_API int rmai_gpu(void *m) { return ((Model *)m)->gpu; }
RMAI_API void rmai_free(void *m) { delete (Model *)m; }

}
