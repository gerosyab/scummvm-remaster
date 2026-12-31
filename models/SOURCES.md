# 업스케일 모델 출처

저장소에 넣은 파일만 적는다.

| 파일 | 원본 | 라이선스 |
| --- | --- | --- |
| anime4k.onnx | Anime4K v4.0.1 Upscale_CNN_x2_VL (bloc97) | MIT |
| fsrcnn.onnx | FSRCNNX_x2_16-0-4-1 (igv) | LGPL-3.0 |
| realesrgan_lite.onnx | realesr-general-x4v3 | BSD-3-Clause |
| realesrgan.onnx | RealESRGAN_x4plus | BSD-3-Clause |
| pixelperfect.onnx | 4x-PixelPerfectV4 | WTFPL |
| dedither.onnx | 4x-FSDedither-Riven | GPL-3.0 |

런타임: ONNX Runtime (MIT), DirectML.

넣지 않은 모델:

- 4x-UltraSharp, 4x-Fatal-Pixels 는 CC-BY-NC-SA-4.0 이라 이 공개 저장소에 넣지 않았다. 개인적으로 쓰려면 `models/ultrasharp.onnx`, `models/fatalpixels.onnx`로 두면 설정 목록에서 고를 수 있다.
- Magpie, Lossless Scaling 은 외부 프로그램이다. 각자 설치한다.
