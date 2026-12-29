
let stream = null;
let video = null;
let timer = null;
let busy = false;
let detected = false;
let starting = false;
let scanner = null;

export async function start(dotnet) {
    if (starting) return;

    if (stream?.getVideoTracks().some(t => t.readyState === "live")) {
        return;
    }

    starting = true;

    try {
        video = document.getElementById("qr-video");

        if (!video) {
            throw new Error("Không tìm thấy khung camera.");
        }

        if (!navigator.mediaDevices?.getUserMedia) {
            throw new Error("Trình duyệt không hỗ trợ camera.");
        }

        if (typeof window.jsQR !== "function") {
            throw new Error("Chưa tải thư viện jsQR.");
        }

        const canvas = document.createElement("canvas");
        const ctx = canvas.getContext("2d", {
            willReadFrequently: true
        });

        if (!ctx) {
            throw new Error("Không tạo được bộ đọc QR.");
        }

        scanner = null;

        if ("BarcodeDetector" in window) {
            try {
                const formats =
                    await BarcodeDetector.getSupportedFormats();

                if (formats.includes("qr_code")) {
                    scanner = new BarcodeDetector({
                        formats: ["qr_code"]
                    });
                }
            } catch (e) {
                console.warn("Không dùng được BarcodeDetector:", e);
            }
        }

        stream = await navigator.mediaDevices.getUserMedia({
            video: {
                width: { ideal: 1920 },
                height: { ideal: 1080 },
                facingMode: { ideal: "environment" }
            },
            audio: false
        });

        video.srcObject = stream;
        video.autoplay = true;
        video.muted = true;
        video.playsInline = true;

        await video.play();

        busy = false;
        detected = false;

        if (timer !== null) {
            clearInterval(timer);
        }

        timer = setInterval(async () => {
            if (busy || detected || !video) return;
            if (!video.isConnected || video.readyState < 2) return;
            if (!video.videoWidth || !video.videoHeight) return;

            busy = true;

            try {
                let result = null;

                // Cách 1: Bộ đọc QR tích hợp trình duyệt
                if (scanner) {
                    const codes = await scanner.detect(video);

                    if (codes.length > 0) {
                        result = codes[0].rawValue;
                    }
                }

                // Cách 2: Thư viện jsQR
                if (!result) {
                    canvas.width = video.videoWidth;
                    canvas.height = video.videoHeight;

                    ctx.drawImage(
                        video,
                        0,
                        0,
                        canvas.width,
                        canvas.height
                    );

                    const frame = ctx.getImageData(
                        0,
                        0,
                        canvas.width,
                        canvas.height
                    );

                    const qr = window.jsQR(
                        frame.data,
                        frame.width,
                        frame.height,
                        {
                            inversionAttempts: "attemptBoth"
                        }
                    );

                    if (qr?.data) {
                        result = qr.data;
                    }
                }

                if (result) {
                    detected = true;

                    console.log("QUÉT THÀNH CÔNG:", result);

                    try {
                        await dotnet.invokeMethodAsync(
                            "NhanMaQR",
                            result
                        );
                    } catch (e) {
                        detected = false;
                        console.error(
                            "Không gửi được QR sang Blazor:",
                            e
                        );
                    }
                }

            } catch (e) {
                console.error("Lỗi nhận diện QR:", e);
            } finally {
                busy = false;
            }

        }, 400);

        console.log(
            "Bộ quét đã sẵn sàng.",
            "BarcodeDetector:",
            scanner !== null,
            "Độ phân giải:",
            video.videoWidth,
            video.videoHeight
        );

    } catch (e) {
        await stop();
        throw e;
    } finally {
        starting = false;
    }
}

export async function stop() {
    if (timer !== null) {
        clearInterval(timer);
        timer = null;
    }

    if (stream) {
        stream.getTracks().forEach(t => t.stop());
        stream = null;
    }

    if (video) {
        video.pause();
        video.srcObject = null;
        video = null;
    }

    scanner = null;
    busy = false;
    detected = false;
}
