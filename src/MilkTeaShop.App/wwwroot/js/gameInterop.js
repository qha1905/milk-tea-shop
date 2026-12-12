let activeLoopId = 0;

function createAudioPlayer() {
    let audioCtx = null;
    let isMuted = false;

    function ensureContext() {
        if (!audioCtx && typeof window !== "undefined") {
            const Ctx = window.AudioContext || window.webkitAudioContext;
            if (Ctx) {
                audioCtx = new Ctx();
            }
        }
        if (audioCtx && audioCtx.state === "suspended") {
            audioCtx.resume().catch(() => {});
        }
        return audioCtx;
    }

    function playTone(freqStart, freqEnd, duration, type, gainPeak, delaySeconds = 0) {
        if (isMuted) return;
        const ctx = ensureContext();
        if (!ctx) return;

        const startAt = ctx.currentTime + delaySeconds;
        const attack = Math.min(0.01, duration * 0.25);
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.type = type;
        osc.frequency.setValueAtTime(freqStart, startAt);
        if (freqEnd !== freqStart) {
            osc.frequency.exponentialRampToValueAtTime(Math.max(40, freqEnd), startAt + duration);
        }

        gain.gain.setValueAtTime(0.0001, startAt);
        gain.gain.exponentialRampToValueAtTime(gainPeak, startAt + attack);
        gain.gain.exponentialRampToValueAtTime(0.0001, startAt + duration);

        osc.connect(gain);
        gain.connect(ctx.destination);
        osc.onended = () => {
            osc.disconnect();
            gain.disconnect();
        };
        osc.start(startAt);
        osc.stop(startAt + duration + 0.02);
    }

    return {
        unlock: ensureContext,
        setMuted(muted) {
            isMuted = Boolean(muted);
        },
        play(soundEvent) {
            if (isMuted) return;

            switch (soundEvent) {
                case "Click":
                    playTone(520, 680, 0.065, "sine", 0.08);
                    break;
                case "ItemReady":
                    playTone(587, 880, 0.11, "triangle", 0.085, 0);
                    playTone(880, 1046, 0.12, "triangle", 0.075, 0.07);
                    break;
                case "ServeSuccess":
                    playTone(523, 784, 0.11, "sine", 0.095, 0);
                    playTone(784, 1046, 0.16, "sine", 0.1, 0.075);
                    break;
                case "CustomerAngry":
                    playTone(260, 160, 0.12, "sawtooth", 0.065, 0);
                    playTone(210, 130, 0.16, "sawtooth", 0.06, 0.09);
                    break;
                case "DayComplete":
                    playTone(523, 659, 0.12, "triangle", 0.09, 0);
                    playTone(659, 784, 0.12, "triangle", 0.095, 0.1);
                    playTone(784, 1046, 0.24, "triangle", 0.105, 0.2);
                    break;
            }
        }
    };
}

function drawHeartPath(ctx, cx, cy, size) {
    const topCurveHeight = size * 0.3;
    ctx.beginPath();
    ctx.moveTo(cx, cy + topCurveHeight);
    ctx.bezierCurveTo(cx, cy - size * 0.45, cx - size, cy - size * 0.45, cx - size, cy + topCurveHeight);
    ctx.bezierCurveTo(cx - size, cy + size * 0.75, cx, cy + size * 1.05, cx, cy + size * 1.35);
    ctx.bezierCurveTo(cx, cy + size * 1.05, cx + size, cy + size * 0.75, cx + size, cy + topCurveHeight);
    ctx.bezierCurveTo(cx + size, cy - size * 0.45, cx, cy - size * 0.45, cx, cy + topCurveHeight);
    ctx.closePath();
}

function drawRoundRectPath(ctx, x, y, w, h, r) {
    const radius = Math.min(r || 0, w / 2, h / 2);
    ctx.beginPath();
    if (typeof ctx.roundRect === "function") {
        ctx.roundRect(x, y, w, h, radius);
    } else {
        ctx.moveTo(x + radius, y);
        ctx.lineTo(x + w - radius, y);
        ctx.quadraticCurveTo(x + w, y, x + w, y + radius);
        ctx.lineTo(x + w, y + h - radius);
        ctx.quadraticCurveTo(x + w, y + h, x + w - radius, y + h);
        ctx.lineTo(x + radius, y + h);
        ctx.quadraticCurveTo(x, y + h, x, y + h - radius);
        ctx.lineTo(x, y + radius);
        ctx.quadraticCurveTo(x, y, x + radius, y);
        ctx.closePath();
    }
}

function executeCommands(ctx, commands, logicalWidth, logicalHeight) {
    ctx.clearRect(0, 0, logicalWidth, logicalHeight);

    for (let i = 0; i < commands.length; i++) {
        const cmd = commands[i];
        const hasAlpha = cmd.alpha !== undefined && cmd.alpha !== null && cmd.alpha < 1;
        if (hasAlpha) {
            ctx.save();
            ctx.globalAlpha = Math.max(0, cmd.alpha);
        }

        switch (cmd.kind) {
            case "Rect":
                if (cmd.fill) {
                    ctx.fillStyle = cmd.fill;
                    ctx.fillRect(cmd.x, cmd.y, cmd.width, cmd.height);
                }
                if (cmd.stroke && cmd.lineWidth > 0) {
                    ctx.strokeStyle = cmd.stroke;
                    ctx.lineWidth = cmd.lineWidth;
                    ctx.strokeRect(cmd.x, cmd.y, cmd.width, cmd.height);
                }
                break;

            case "RoundRect":
                drawRoundRectPath(ctx, cmd.x, cmd.y, cmd.width, cmd.height, cmd.radius);
                if (cmd.fill) {
                    ctx.fillStyle = cmd.fill;
                    ctx.fill();
                }
                if (cmd.stroke && cmd.lineWidth > 0) {
                    ctx.strokeStyle = cmd.stroke;
                    ctx.lineWidth = cmd.lineWidth;
                    ctx.stroke();
                }
                break;

            case "GradientRect": {
                const grad = ctx.createLinearGradient(cmd.x, cmd.y, cmd.x, cmd.y + cmd.height);
                grad.addColorStop(0, cmd.fill || "#FFFFFF");
                grad.addColorStop(1, cmd.fillEnd || cmd.fill || "#FFFFFF");
                ctx.fillStyle = grad;
                ctx.fillRect(cmd.x, cmd.y, cmd.width, cmd.height);
                break;
            }

            case "Circle":
                ctx.beginPath();
                ctx.arc(cmd.x, cmd.y, cmd.radius, 0, Math.PI * 2);
                if (cmd.fill) {
                    ctx.fillStyle = cmd.fill;
                    ctx.fill();
                }
                if (cmd.stroke && cmd.lineWidth > 0) {
                    ctx.strokeStyle = cmd.stroke;
                    ctx.lineWidth = cmd.lineWidth;
                    ctx.stroke();
                }
                break;

            case "Arc":
                ctx.beginPath();
                ctx.arc(cmd.x, cmd.y, cmd.radius, cmd.startAngle || 0, cmd.endAngle || Math.PI);
                if (cmd.fill) {
                    ctx.fillStyle = cmd.fill;
                    ctx.fill();
                }
                if (cmd.stroke && cmd.lineWidth > 0) {
                    ctx.strokeStyle = cmd.stroke;
                    ctx.lineWidth = cmd.lineWidth;
                    ctx.lineCap = "round";
                    ctx.stroke();
                }
                break;

            case "Line":
                ctx.beginPath();
                ctx.moveTo(cmd.x, cmd.y);
                ctx.lineTo(cmd.x2, cmd.y2);
                ctx.strokeStyle = cmd.stroke || "#000000";
                ctx.lineWidth = cmd.lineWidth || 1;
                ctx.lineCap = "round";
                ctx.stroke();
                break;

            case "Text":
                ctx.font = cmd.font || "16px sans-serif";
                ctx.fillStyle = cmd.fill || "#000000";
                ctx.textAlign = cmd.align || "left";
                ctx.textBaseline = cmd.baseline || "alphabetic";
                ctx.fillText(cmd.text || "", cmd.x, cmd.y);
                break;

            case "Heart":
                drawHeartPath(ctx, cmd.x, cmd.y - cmd.radius * 0.45, cmd.radius);
                if (cmd.fill) {
                    ctx.fillStyle = cmd.fill;
                    ctx.fill();
                }
                if (cmd.stroke && cmd.lineWidth > 0) {
                    ctx.strokeStyle = cmd.stroke;
                    ctx.lineWidth = cmd.lineWidth;
                    ctx.stroke();
                }
                break;
        }

        if (hasAlpha) {
            ctx.restore();
        }
    }
}

export async function initGameCanvas(canvasId, logicalWidth, logicalHeight) {
    const canvas = document.getElementById(canvasId);
    if (!canvas) {
        throw new Error(`Canvas element '#${canvasId}' not found.`);
    }

    const ctx = canvas.getContext("2d");
    const exports = await globalThis.Blazor.runtime.getAssemblyExports("MilkTeaShop.App");
    const stepFrame = exports.MilkTeaShop.App.Interop.GameInterop.StepFrame;
    const audio = createAudioPlayer();

    let scale = 1;
    let dpr = 1;

    function resizeCanvas() {
        dpr = Math.min(window.devicePixelRatio || 1, 2);
        const availW = Math.max(320, window.innerWidth);
        const availH = Math.max(180, window.innerHeight);
        scale = Math.min(availW / logicalWidth, availH / logicalHeight);

        const cssWidth = Math.floor(logicalWidth * scale);
        const cssHeight = Math.floor(logicalHeight * scale);
        canvas.style.width = `${cssWidth}px`;
        canvas.style.height = `${cssHeight}px`;
        canvas.width = Math.round(cssWidth * dpr);
        canvas.height = Math.round(cssHeight * dpr);
    }

    resizeCanvas();
    window.addEventListener("resize", resizeCanvas);

    const input = {
        x: 0,
        y: 0,
        isDown: false,
        justPressed: false,
        justReleased: false
    };

    function updatePointerCoords(ev) {
        const rect = canvas.getBoundingClientRect();
        if (rect.width <= 0 || rect.height <= 0) return;
        const normX = ((ev.clientX - rect.left) / rect.width) * logicalWidth;
        const normY = ((ev.clientY - rect.top) / rect.height) * logicalHeight;
        input.x = Math.max(0, Math.min(logicalWidth, normX));
        input.y = Math.max(0, Math.min(logicalHeight, normY));
    }

    canvas.addEventListener("pointerdown", (ev) => {
        ev.preventDefault();
        audio.unlock();
        updatePointerCoords(ev);
        input.isDown = true;
        input.justPressed = true;
        if (canvas.setPointerCapture) {
            try { canvas.setPointerCapture(ev.pointerId); } catch { /* ignore */ }
        }
    });

    canvas.addEventListener("pointermove", (ev) => {
        updatePointerCoords(ev);
    });

    function handlePointerEnd(ev) {
        audio.unlock();
        updatePointerCoords(ev);
        if (input.isDown) {
            input.isDown = false;
            input.justReleased = true;
        }
    }

    canvas.addEventListener("pointerup", handlePointerEnd);
    canvas.addEventListener("pointercancel", handlePointerEnd);

    if (activeLoopId) {
        cancelAnimationFrame(activeLoopId);
    }

    let lastTime = performance.now();

    function tick(now) {
        const rawDelta = (now - lastTime) / 1000;
        lastTime = now;
        const deltaTime = Math.min(Math.max(rawDelta, 0), 0.1);

        const payloadJson = stepFrame(
            deltaTime,
            input.x,
            input.y,
            input.isDown,
            input.justPressed,
            input.justReleased
        );

        input.justPressed = false;
        input.justReleased = false;

        const payload = JSON.parse(payloadJson);
        ctx.setTransform(scale * dpr, 0, 0, scale * dpr, 0, 0);
        executeCommands(ctx, payload.commands || [], logicalWidth, logicalHeight);

        audio.setMuted(Boolean(payload.isMuted));
        if (!payload.isMuted && payload.soundEvents) {
            for (let i = 0; i < payload.soundEvents.length; i++) {
                audio.play(payload.soundEvents[i]);
            }
        }

        activeLoopId = requestAnimationFrame(tick);
    }

    activeLoopId = requestAnimationFrame(tick);
}

export function storageGet(key) {
    try {
        return window.localStorage.getItem(key);
    } catch {
        return null;
    }
}

export function storageSet(key, value) {
    try {
        window.localStorage.setItem(key, value);
    } catch {
        // Bỏ qua khi bị chặn quyền lưu trữ
    }
}

export function storageRemove(key) {
    try {
        window.localStorage.removeItem(key);
    } catch {
        // Bỏ qua khi bị chặn quyền lưu trữ
    }
}
