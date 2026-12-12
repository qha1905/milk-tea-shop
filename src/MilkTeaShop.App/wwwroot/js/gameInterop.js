let activeLoopId = 0;

const LOFI_TRACKS = {
    phep_mau_lofi: {
        youtubeId: "jPjQJYKhhk4",
        bpm: 76,
        chords: [
            [174.61, 220.0, 261.63, 329.63], // Fmaj7
            [196.0, 246.94, 293.66, 392.0],  // G6
            [164.81, 196.0, 246.94, 293.66], // Em7
            [110.0, 164.81, 196.0, 261.63]   // Am7
        ],
        bass: [87.31, 98.0, 82.41, 55.0],
        melody: [523.25, 587.33, 659.25, 0, 587.33, 523.25, 493.88, 0, 440.0, 493.88, 523.25, 0, 392.0, 440.0, 523.25, 0]
    },
    tung_ngay_yeu_em_lofi: {
        youtubeId: "f-VsoLm4i5c",
        bpm: 82,
        chords: [
            [130.81, 164.81, 196.0, 246.94], // Cmaj7
            [196.0, 246.94, 293.66, 329.63], // G6
            [110.0, 164.81, 196.0, 246.94],  // Am9
            [174.61, 220.0, 261.63, 329.63]  // Fmaj7
        ],
        bass: [65.41, 98.0, 55.0, 87.31],
        melody: [659.25, 0, 587.33, 523.25, 587.33, 0, 493.88, 440.0, 523.25, 0, 440.0, 392.0, 440.0, 523.25, 587.33, 0]
    },
    bau_troi_moi_lofi: {
        youtubeId: "Z1D26z9l8y8",
        bpm: 86,
        chords: [
            [196.0, 246.94, 293.66, 369.99], // Gmaj7
            [146.83, 185.0, 220.0, 293.66],  // Dadd9
            [164.81, 196.0, 246.94, 293.66], // Em7
            [130.81, 164.81, 196.0, 246.94]  // Cmaj7
        ],
        bass: [98.0, 73.42, 82.41, 65.41],
        melody: [587.33, 659.25, 0, 739.99, 659.25, 587.33, 493.88, 0, 523.25, 587.33, 659.25, 0, 587.33, 493.88, 440.0, 0]
    },
    chuyen_chung_ta_sau_nay_lofi: {
        youtubeId: "n8mpshmZ1L4",
        bpm: 70,
        chords: [
            [146.83, 174.61, 220.0, 261.63, 329.63], // Dm9
            [196.0, 246.94, 293.66, 349.23],         // G7
            [130.81, 164.81, 196.0, 246.94, 329.63], // Cmaj9
            [110.0, 164.81, 196.0, 246.94]           // Am7
        ],
        bass: [73.42, 98.0, 65.41, 55.0],
        melody: [440.0, 0, 523.25, 493.88, 440.0, 0, 392.0, 329.63, 349.23, 0, 440.0, 392.0, 329.63, 0, 293.66, 0]
    },
    milk_tea_afternoon: {
        youtubeId: null,
        bpm: 74,
        chords: [
            [174.61, 220.0, 261.63, 329.63], // Fmaj7
            [164.81, 196.0, 246.94, 293.66], // Em7
            [146.83, 174.61, 220.0, 261.63], // Dm7
            [130.81, 164.81, 196.0, 246.94]  // Cmaj7
        ],
        bass: [87.31, 82.41, 73.42, 65.41],
        melody: [523.25, 0, 493.88, 440.0, 392.0, 0, 440.0, 523.25, 587.33, 0, 523.25, 493.88, 440.0, 0, 392.0, 0]
    },
    saigon_rain: {
        youtubeId: null,
        bpm: 72,
        chords: [
            [146.83, 174.61, 220.0, 261.63], // Dm7
            [196.0, 246.94, 293.66, 349.23], // G7
            [130.81, 164.81, 196.0, 246.94], // Cmaj7
            [110.0, 164.81, 196.0, 261.63]   // Am7
        ],
        bass: [73.42, 98.0, 65.41, 55.0],
        melody: [440.0, 523.25, 0, 493.88, 440.0, 392.0, 0, 349.23, 392.0, 440.0, 0, 523.25, 493.88, 0, 392.0, 0]
    },
    morning_coffee_lofi: {
        youtubeId: null,
        bpm: 84,
        chords: [
            [196.0, 246.94, 293.66, 369.99], // Gmaj7
            [164.81, 196.0, 246.94, 293.66], // Em7
            [110.0, 130.81, 164.81, 196.0],  // Am7
            [146.83, 185.0, 220.0, 261.63]   // D7
        ],
        bass: [98.0, 82.41, 55.0, 73.42],
        melody: [587.33, 0, 659.25, 587.33, 493.88, 0, 523.25, 587.33, 659.25, 0, 739.99, 659.25, 587.33, 493.88, 440.0, 0]
    },
    late_night_lamp_lofi: {
        youtubeId: null,
        bpm: 68,
        chords: [
            [130.81, 155.56, 196.0, 233.08], // Cm7
            [174.61, 207.65, 261.63, 311.13],// Fm7
            [116.54, 146.83, 174.61, 207.65],// Bb7
            [155.56, 196.0, 233.08, 293.66]  // Ebmaj7
        ],
        bass: [65.41, 87.31, 58.27, 77.78],
        melody: [392.0, 0, 466.16, 440.0, 392.0, 0, 349.23, 311.13, 349.23, 0, 392.0, 466.16, 523.25, 0, 466.16, 0]
    }
};

let ytApiPromise = null;

function loadYouTubeIframeApi() {
    if (typeof window === "undefined" || typeof document === "undefined") {
        return Promise.reject(new Error("No browser DOM"));
    }
    if (window.YT && typeof window.YT.Player === "function") {
        return Promise.resolve(window.YT);
    }
    if (ytApiPromise) {
        return ytApiPromise;
    }

    ytApiPromise = new Promise((resolve, reject) => {
        const timeoutId = window.setTimeout(() => reject(new Error("YouTube API timeout")), 7000);
        const prevReady = window.onYouTubeIframeAPIReady;
        window.onYouTubeIframeAPIReady = () => {
            window.clearTimeout(timeoutId);
            if (typeof prevReady === "function") {
                try { prevReady(); } catch { /* ignore */ }
            }
            resolve(window.YT);
        };

        if (!document.getElementById("youtube-iframe-api-script")) {
            const script = document.createElement("script");
            script.id = "youtube-iframe-api-script";
            script.src = "https://www.youtube.com/iframe_api";
            script.async = true;
            script.onerror = () => {
                window.clearTimeout(timeoutId);
                reject(new Error("YouTube API script load failed"));
            };
            document.head.appendChild(script);
        }
    });

    return ytApiPromise;
}

function createAudioPlayer() {
    let audioCtx = null;
    let isMuted = false;
    let musicEnabled = true;
    let userUnlocked = false;
    let activeTrackId = "milk_tea_afternoon";
    let activeYoutubeId = null;
    let bgmMasterGain = null;
    let bgmFilter = null;
    let noiseBuffer = null;
    let schedulerTimer = null;
    let nextStepTime = 0;
    let stepIndex = 0;

    // Bộ phát nhạc có lời chính thức qua YouTube IFrame API (tự dự phòng Lofi khi mất mạng)
    let ytPlayer = null;
    let ytReady = false;
    let ytInitStarted = false;
    let ytApiUnavailable = false;
    let ytLoadedVideoId = null;
    let ytState = -1; // -1 unstarted, 0 ended, 1 playing, 2 paused, 3 buffering
    let ytLoadTimeout = null;
    const ytFailedIds = new Set();

    function ensureContext() {
        if (!audioCtx && typeof window !== "undefined") {
            const Ctx = window.AudioContext || window.webkitAudioContext;
            if (Ctx) {
                audioCtx = new Ctx();
                bgmFilter = audioCtx.createBiquadFilter();
                bgmFilter.type = "lowpass";
                bgmFilter.frequency.value = 1750;
                bgmFilter.Q.value = 0.7;

                bgmMasterGain = audioCtx.createGain();
                bgmMasterGain.gain.value = 0.0001;

                bgmFilter.connect(bgmMasterGain);
                bgmMasterGain.connect(audioCtx.destination);

                // Buffer nhiễu nhẹ cho trống snare/hi-hat lofi dự phòng
                const sampleRate = audioCtx.sampleRate;
                const length = Math.floor(sampleRate * 0.25);
                noiseBuffer = audioCtx.createBuffer(1, length, sampleRate);
                const data = noiseBuffer.getChannelData(0);
                for (let i = 0; i < length; i++) {
                    data[i] = Math.random() * 2 - 1;
                }
            }
        }
        if (audioCtx && audioCtx.state === "suspended") {
            audioCtx.resume().catch(() => {});
        }
        return audioCtx;
    }

    function canUseVocalYoutube() {
        return !ytApiUnavailable && Boolean(activeYoutubeId) && !ytFailedIds.has(activeYoutubeId);
    }

    function ensureYouTubePlayer() {
        if (ytInitStarted || ytApiUnavailable || typeof document === "undefined") {
            return;
        }
        ytInitStarted = true;

        loadYouTubeIframeApi()
            .then((YT) => {
                let host = document.getElementById("milkTeaYtVocalHost");
                if (!host) {
                    host = document.createElement("div");
                    host.id = "milkTeaYtVocalHost";
                    host.setAttribute("aria-hidden", "true");
                    host.style.cssText =
                        "position:fixed;right:0;bottom:0;width:200px;height:200px;opacity:0.001;pointer-events:none;z-index:-1;overflow:hidden;";
                    document.body.appendChild(host);
                }

                ytPlayer = new YT.Player(host, {
                    width: 200,
                    height: 200,
                    videoId: activeYoutubeId,
                    playerVars: {
                        autoplay: 0,
                        controls: 0,
                        disablekb: 1,
                        fs: 0,
                        modestbranding: 1,
                        playsinline: 1,
                        rel: 0,
                        origin: window.location.origin
                    },
                    events: {
                        onReady: () => {
                            ytReady = true;
                            ytLoadedVideoId = activeYoutubeId;
                            try { ytPlayer.setVolume(48); } catch { /* ignore */ }
                            syncYoutubePlayback(false);
                            updateBgmGain();
                        },
                        onStateChange: (ev) => {
                            ytState = ev.data;
                            if (ytState === 1) {
                                if (ytLoadTimeout) {
                                    window.clearTimeout(ytLoadTimeout);
                                    ytLoadTimeout = null;
                                }
                            } else if (ytState === 0 && musicEnabled && !isMuted && userUnlocked) {
                                // Tự động phát lặp lại bài hát có lời khi hết bài
                                try {
                                    ytPlayer.seekTo(0, true);
                                    ytPlayer.playVideo();
                                } catch { /* ignore */ }
                            }
                            updateBgmGain();
                        },
                        onError: () => {
                            if (activeYoutubeId) {
                                ytFailedIds.add(activeYoutubeId);
                            }
                            ytState = -1;
                            if (ytLoadTimeout) {
                                window.clearTimeout(ytLoadTimeout);
                                ytLoadTimeout = null;
                            }
                            updateBgmGain();
                        }
                    }
                });
            })
            .catch(() => {
                ytApiUnavailable = true;
                updateBgmGain();
            });
    }

    function syncYoutubePlayback(fromUserGesture) {
        if (!ytReady || !ytPlayer) {
            return;
        }

        const shouldPlay = !isMuted && musicEnabled && userUnlocked && canUseVocalYoutube();
        if (!shouldPlay) {
            if (ytState === 1 || ytState === 3) {
                try { ytPlayer.pauseVideo(); } catch { /* ignore */ }
            }
            return;
        }

        try {
            ytPlayer.unMute();
            ytPlayer.setVolume(48);

            if (ytLoadedVideoId !== activeYoutubeId) {
                ytLoadedVideoId = activeYoutubeId;
                ytState = 3;
                ytPlayer.loadVideoById({ videoId: activeYoutubeId, startSeconds: 0 });
                armVocalLoadFallback(activeYoutubeId);
            } else if (ytState !== 1 && ytState !== 3) {
                ytPlayer.playVideo();
                if (fromUserGesture) {
                    armVocalLoadFallback(activeYoutubeId);
                }
            }
        } catch {
            ytFailedIds.add(activeYoutubeId);
        }
    }

    function armVocalLoadFallback(expectedVideoId) {
        if (ytLoadTimeout) {
            window.clearTimeout(ytLoadTimeout);
        }
        // Nếu sau 6 giây YouTube chưa thể phát (mất mạng / bị chặn nhúng) -> tự chuyển sang Lofi dự phòng
        ytLoadTimeout = window.setTimeout(() => {
            if (activeYoutubeId === expectedVideoId && ytState !== 1 && musicEnabled && !isMuted) {
                ytFailedIds.add(expectedVideoId);
                updateBgmGain();
            }
        }, 6000);
    }

    function updateBgmGain() {
        const wantsMusic = !isMuted && musicEnabled && userUnlocked && Boolean(activeTrackId);
        // Nếu nhạc có lời YouTube sẵn sàng / đang đệm phát -> tắt synth dự phòng để tránh 2 nhạc chồng nhau
        const vocalHandlesAudio = canUseVocalYoutube() && (!ytInitStarted || ytReady || ytState === 1 || ytState === 3);
        const shouldPlayFallbackSynth = wantsMusic && !vocalHandlesAudio;

        if (!audioCtx || !bgmMasterGain) return;
        const target = shouldPlayFallbackSynth ? 0.28 : 0.0001;
        bgmMasterGain.gain.cancelScheduledValues(audioCtx.currentTime);
        bgmMasterGain.gain.setTargetAtTime(target, audioCtx.currentTime, 0.08);

        if (shouldPlayFallbackSynth && !schedulerTimer) {
            nextStepTime = audioCtx.currentTime + 0.06;
            schedulerTimer = window.setInterval(scheduleLofiSteps, 90);
        } else if (!shouldPlayFallbackSynth && schedulerTimer) {
            window.clearInterval(schedulerTimer);
            schedulerTimer = null;
        }
    }

    function playRhodesChord(ctx, freqs, startAt, duration) {
        for (let i = 0; i < freqs.length; i++) {
            const osc = ctx.createOscillator();
            const g = ctx.createGain();
            osc.type = i % 2 === 0 ? "triangle" : "sine";
            // Detune cực nhẹ tạo chất lofi analog ấm áp
            osc.frequency.setValueAtTime(freqs[i], startAt);
            osc.detune.setValueAtTime((i - 1.5) * 4, startAt);

            g.gain.setValueAtTime(0.0001, startAt);
            g.gain.linearRampToValueAtTime(0.065 / freqs.length, startAt + 0.04);
            g.gain.exponentialRampToValueAtTime(0.0008, startAt + duration);

            osc.connect(g);
            g.connect(bgmFilter);
            osc.start(startAt);
            osc.stop(startAt + duration + 0.05);
            osc.onended = () => { osc.disconnect(); g.disconnect(); };
        }
    }

    function playLofiBass(ctx, freq, startAt, duration) {
        const osc = ctx.createOscillator();
        const g = ctx.createGain();
        osc.type = "sine";
        osc.frequency.setValueAtTime(freq, startAt);
        g.gain.setValueAtTime(0.0001, startAt);
        g.gain.linearRampToValueAtTime(0.11, startAt + 0.03);
        g.gain.exponentialRampToValueAtTime(0.001, startAt + duration);

        osc.connect(g);
        g.connect(bgmFilter);
        osc.start(startAt);
        osc.stop(startAt + duration + 0.04);
        osc.onended = () => { osc.disconnect(); g.disconnect(); };
    }

    function playLofiMelody(ctx, freq, startAt, duration) {
        if (!freq) return;
        const osc = ctx.createOscillator();
        const g = ctx.createGain();
        osc.type = "sine";
        osc.frequency.setValueAtTime(freq, startAt);
        g.gain.setValueAtTime(0.0001, startAt);
        g.gain.linearRampToValueAtTime(0.048, startAt + 0.02);
        g.gain.exponentialRampToValueAtTime(0.0008, startAt + duration);

        osc.connect(g);
        g.connect(bgmFilter);
        osc.start(startAt);
        osc.stop(startAt + duration + 0.04);
        osc.onended = () => { osc.disconnect(); g.disconnect(); };
    }

    function playLofiKick(ctx, startAt) {
        const osc = ctx.createOscillator();
        const g = ctx.createGain();
        osc.type = "sine";
        osc.frequency.setValueAtTime(115, startAt);
        osc.frequency.exponentialRampToValueAtTime(42, startAt + 0.14);
        g.gain.setValueAtTime(0.16, startAt);
        g.gain.exponentialRampToValueAtTime(0.001, startAt + 0.18);

        osc.connect(g);
        g.connect(bgmFilter);
        osc.start(startAt);
        osc.stop(startAt + 0.2);
        osc.onended = () => { osc.disconnect(); g.disconnect(); };
    }

    function playLofiNoiseHit(ctx, startAt, isSnare) {
        if (!noiseBuffer) return;
        const src = ctx.createBufferSource();
        src.buffer = noiseBuffer;
        const filter = ctx.createBiquadFilter();
        filter.type = isSnare ? "bandpass" : "highpass";
        filter.frequency.value = isSnare ? 1200 : 4200;

        const g = ctx.createGain();
        const peak = isSnare ? 0.055 : 0.018;
        const dur = isSnare ? 0.11 : 0.04;
        g.gain.setValueAtTime(peak, startAt);
        g.gain.exponentialRampToValueAtTime(0.0008, startAt + dur);

        src.connect(filter);
        filter.connect(g);
        g.connect(bgmFilter);
        src.start(startAt);
        src.stop(startAt + dur + 0.02);
        src.onended = () => { src.disconnect(); filter.disconnect(); g.disconnect(); };
    }

    function scheduleLofiSteps() {
        if (!audioCtx || audioCtx.state !== "running" || isMuted || !musicEnabled || document.hidden) {
            return;
        }

        const track = LOFI_TRACKS[activeTrackId] || LOFI_TRACKS.milk_tea_afternoon;
        const eighthDur = 60.0 / track.bpm / 2.0;

        // Chống treo Safari khi quay lại tab sau khi khóa màn hình: không tạo hàng trăm node âm thanh bù thời gian trôi qua
        if (nextStepTime < audioCtx.currentTime - 0.15) {
            nextStepTime = audioCtx.currentTime + 0.05;
        }

        let scheduled = 0;
        while (nextStepTime < audioCtx.currentTime + 0.28 && scheduled < 4) {
            scheduled++;
            const barIndex = Math.floor(stepIndex / 8) % track.chords.length;
            const beatStep = stepIndex % 8;
            const swingOffset = beatStep % 2 === 1 ? eighthDur * 0.12 : 0;
            const t = nextStepTime + swingOffset;

            if (beatStep === 0) {
                playRhodesChord(audioCtx, track.chords[barIndex], t, eighthDur * 7.4);
                playLofiBass(audioCtx, track.bass[barIndex], t, eighthDur * 3.6);
            } else if (beatStep === 5) {
                playLofiBass(audioCtx, track.bass[barIndex] * 1.25, t, eighthDur * 2.2);
            }

            if (stepIndex % 2 === 0) {
                const melNote = track.melody[Math.floor(stepIndex / 2) % track.melody.length];
                if (melNote) {
                    playLofiMelody(audioCtx, melNote, t, eighthDur * 2.1);
                }
            }

            if (beatStep === 0 || beatStep === 5) {
                playLofiKick(audioCtx, t);
            }
            if (beatStep === 2 || beatStep === 6) {
                playLofiNoiseHit(audioCtx, t, true);
            }
            if (beatStep % 2 === 1) {
                playLofiNoiseHit(audioCtx, t, false);
            }

            nextStepTime += eighthDur;
            stepIndex = (stepIndex + 1) % 64;
        }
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
        unlock() {
            userUnlocked = true;
            ensureContext();
            if (canUseVocalYoutube()) {
                ensureYouTubePlayer();
                syncYoutubePlayback(true);
            }
            updateBgmGain();
        },
        setMuted(muted) {
            const next = Boolean(muted);
            if (next !== isMuted) {
                isMuted = next;
                syncYoutubePlayback(false);
                updateBgmGain();
            }
        },
        syncMusic(trackId, enabled, youtubeVideoId) {
            const nextEnabled = Boolean(enabled);
            const nextTrack = trackId || "milk_tea_afternoon";
            const trackDef = LOFI_TRACKS[nextTrack];
            const nextYtId = youtubeVideoId ? youtubeVideoId : (trackDef ? trackDef.youtubeId : null);

            let changed = false;
            if (nextTrack !== activeTrackId || nextYtId !== activeYoutubeId) {
                activeTrackId = nextTrack;
                activeYoutubeId = nextYtId;
                stepIndex = 0;
                changed = true;
            }
            if (nextEnabled !== musicEnabled) {
                musicEnabled = nextEnabled;
                changed = true;
            }
            if (changed) {
                if (canUseVocalYoutube()) {
                    ensureYouTubePlayer();
                }
                syncYoutubePlayback(false);
                updateBgmGain();
            }
        },
        dispose() {
            if (schedulerTimer) {
                window.clearInterval(schedulerTimer);
                schedulerTimer = null;
            }
            if (ytLoadTimeout) {
                window.clearTimeout(ytLoadTimeout);
                ytLoadTimeout = null;
            }
            if (ytPlayer && typeof ytPlayer.pauseVideo === "function") {
                try { ytPlayer.pauseVideo(); } catch { /* ignore */ }
            }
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

function executeCommands(ctx, commands, logicalWidth, logicalHeight, bleed) {
    const bleedLeft = bleed ? bleed.left : 0;
    const bleedRight = bleed ? bleed.right : 0;
    const bleedTop = bleed ? bleed.top : 0;
    const bleedBottom = bleed ? bleed.bottom : 0;
    const hasBleed = bleedLeft > 0.1 || bleedRight > 0.1 || bleedTop > 0.1 || bleedBottom > 0.1;

    let curAlpha = 1;
    let curFill = null;
    let curStroke = null;
    let curLineWidth = -1;
    let curFont = "";
    let curAlign = "";
    let curBaseline = "";

    ctx.globalAlpha = 1;
    ctx.lineCap = "round";

    if (hasBleed) {
        ctx.fillStyle = "#F3DFC8";
        curFill = "#F3DFC8";
        ctx.fillRect(
            -bleedLeft - 2,
            -bleedTop - 2,
            logicalWidth + bleedLeft + bleedRight + 4,
            logicalHeight + bleedTop + bleedBottom + 4
        );
    }

    for (let i = 0; i < commands.length; i++) {
        const cmd = commands[i];
        const nextAlpha = cmd.a !== undefined && cmd.a !== null
            ? (cmd.a < 0 ? 0 : (cmd.a > 1 ? 1 : cmd.a))
            : 1;
        if (nextAlpha !== curAlpha) {
            ctx.globalAlpha = nextAlpha;
            curAlpha = nextAlpha;
        }

        const k = cmd.k || 0;
        const x = cmd.x || 0;
        const y = cmd.y || 0;

        switch (k) {
            case 0: { // Rect
                let rx = x;
                let ry = y;
                let rw = cmd.w || 0;
                let rh = cmd.h || 0;
                if (hasBleed && rx <= 0.5 && rw >= logicalWidth - 1) {
                    rx -= bleedLeft + 1;
                    rw += bleedLeft + bleedRight + 2;
                    if (ry <= 0.5) {
                        ry -= bleedTop + 1;
                        rh += bleedTop + 1;
                    }
                    if (y + (cmd.h || 0) >= logicalHeight - 1) {
                        rh += bleedBottom + 1;
                    }
                }
                if (cmd.f) {
                    if (cmd.f !== curFill) {
                        ctx.fillStyle = cmd.f;
                        curFill = cmd.f;
                    }
                    ctx.fillRect(rx, ry, rw, rh);
                }
                if (cmd.s && cmd.lw > 0) {
                    if (cmd.s !== curStroke) {
                        ctx.strokeStyle = cmd.s;
                        curStroke = cmd.s;
                    }
                    if (cmd.lw !== curLineWidth) {
                        ctx.lineWidth = cmd.lw;
                        curLineWidth = cmd.lw;
                    }
                    ctx.strokeRect(rx, ry, rw, rh);
                }
                break;
            }

            case 1: { // RoundRect
                drawRoundRectPath(ctx, x, y, cmd.w || 0, cmd.h || 0, cmd.r || 0);
                if (cmd.f) {
                    if (cmd.f !== curFill) {
                        ctx.fillStyle = cmd.f;
                        curFill = cmd.f;
                    }
                    ctx.fill();
                }
                if (cmd.s && cmd.lw > 0) {
                    if (cmd.s !== curStroke) {
                        ctx.strokeStyle = cmd.s;
                        curStroke = cmd.s;
                    }
                    if (cmd.lw !== curLineWidth) {
                        ctx.lineWidth = cmd.lw;
                        curLineWidth = cmd.lw;
                    }
                    ctx.stroke();
                }
                break;
            }

            case 2: { // Circle
                ctx.beginPath();
                ctx.arc(x, y, cmd.r || 0, 0, Math.PI * 2);
                if (cmd.f) {
                    if (cmd.f !== curFill) {
                        ctx.fillStyle = cmd.f;
                        curFill = cmd.f;
                    }
                    ctx.fill();
                }
                if (cmd.s && cmd.lw > 0) {
                    if (cmd.s !== curStroke) {
                        ctx.strokeStyle = cmd.s;
                        curStroke = cmd.s;
                    }
                    if (cmd.lw !== curLineWidth) {
                        ctx.lineWidth = cmd.lw;
                        curLineWidth = cmd.lw;
                    }
                    ctx.stroke();
                }
                break;
            }

            case 3: { // Arc
                ctx.beginPath();
                ctx.arc(x, y, cmd.r || 0, cmd.sa || 0, cmd.ea || 0);
                if (cmd.f) {
                    if (cmd.f !== curFill) {
                        ctx.fillStyle = cmd.f;
                        curFill = cmd.f;
                    }
                    ctx.fill();
                }
                if (cmd.s && cmd.lw > 0) {
                    if (cmd.s !== curStroke) {
                        ctx.strokeStyle = cmd.s;
                        curStroke = cmd.s;
                    }
                    if (cmd.lw !== curLineWidth) {
                        ctx.lineWidth = cmd.lw;
                        curLineWidth = cmd.lw;
                    }
                    ctx.stroke();
                }
                break;
            }

            case 4: { // Line
                const stroke = cmd.s || "#000000";
                const lw = cmd.lw || 1;
                let lx1 = x;
                let lx2 = cmd.x2 || 0;
                const ly2 = cmd.y2 || 0;
                if (hasBleed && lx1 <= 0.5 && lx2 >= logicalWidth - 1 && Math.abs(y - ly2) < 0.5) {
                    lx1 -= bleedLeft + 1;
                    lx2 += bleedRight + 1;
                }
                ctx.beginPath();
                ctx.moveTo(lx1, y);
                ctx.lineTo(lx2, ly2);
                if (stroke !== curStroke) {
                    ctx.strokeStyle = stroke;
                    curStroke = stroke;
                }
                if (lw !== curLineWidth) {
                    ctx.lineWidth = lw;
                    curLineWidth = lw;
                }
                ctx.stroke();
                break;
            }

            case 5: { // Text
                const font = cmd.fn || "16px sans-serif";
                const fill = cmd.f || "#000000";
                const align = cmd.al || "left";
                const baseline = cmd.bl || "alphabetic";
                if (font !== curFont) {
                    ctx.font = font;
                    curFont = font;
                }
                if (fill !== curFill) {
                    ctx.fillStyle = fill;
                    curFill = fill;
                }
                if (align !== curAlign) {
                    ctx.textAlign = align;
                    curAlign = align;
                }
                if (baseline !== curBaseline) {
                    ctx.textBaseline = baseline;
                    curBaseline = baseline;
                }
                ctx.fillText(cmd.t || "", x, y);
                break;
            }

            case 6: { // GradientRect
                let gx = x;
                let gy = y;
                let gw = cmd.w || 0;
                let gh = cmd.h || 0;
                const origH = gh;
                if (hasBleed && gx <= 0.5 && gw >= logicalWidth - 1) {
                    gx -= bleedLeft + 1;
                    gw += bleedLeft + bleedRight + 2;
                    if (gy <= 0.5) {
                        gy -= bleedTop + 1;
                        gh += bleedTop + 1;
                    }
                    if (y + origH >= logicalHeight - 1) {
                        gh += bleedBottom + 1;
                    }
                }
                const grad = ctx.createLinearGradient(gx, y, gx, y + origH);
                grad.addColorStop(0, cmd.f || "#FFFFFF");
                grad.addColorStop(1, cmd.fe || cmd.f || "#FFFFFF");
                ctx.fillStyle = grad;
                curFill = null;
                ctx.fillRect(gx, gy, gw, gh);
                break;
            }

            case 7: { // Heart
                const radius = cmd.r || 0;
                drawHeartPath(ctx, x, y - radius * 0.45, radius);
                if (cmd.f) {
                    if (cmd.f !== curFill) {
                        ctx.fillStyle = cmd.f;
                        curFill = cmd.f;
                    }
                    ctx.fill();
                }
                if (cmd.s && cmd.lw > 0) {
                    if (cmd.s !== curStroke) {
                        ctx.strokeStyle = cmd.s;
                        curStroke = cmd.s;
                    }
                    if (cmd.lw !== curLineWidth) {
                        ctx.lineWidth = cmd.lw;
                        curLineWidth = cmd.lw;
                    }
                    ctx.stroke();
                }
                break;
            }
        }
    }

    if (curAlpha !== 1) {
        ctx.globalAlpha = 1;
    }
}

export async function initGameCanvas(canvasId, logicalWidth, logicalHeight) {
    const canvas = document.getElementById(canvasId);
    if (!canvas) {
        throw new Error(`Canvas element '#${canvasId}' not found.`);
    }

    const ctx = canvas.getContext("2d", { alpha: false }) || canvas.getContext("2d");
    const exports = await globalThis.Blazor.runtime.getAssemblyExports("MilkTeaShop.App");
    const stepFrame = exports.MilkTeaShop.App.Interop.GameInterop.StepFrame;
    const saveNow = exports.MilkTeaShop.App.Interop.GameInterop.SaveNow;
    const audio = createAudioPlayer();

    let safeProbe = document.getElementById("milkTeaSafeAreaProbe");
    if (!safeProbe && typeof document !== "undefined" && document.body) {
        safeProbe = document.createElement("div");
        safeProbe.id = "milkTeaSafeAreaProbe";
        safeProbe.className = "safe-area-probe";
        safeProbe.setAttribute("aria-hidden", "true");
        document.body.appendChild(safeProbe);
    }

    let cssWidth = logicalWidth;
    let cssHeight = logicalHeight;
    let contentX = 0;
    let contentY = 0;
    let contentW = logicalWidth;
    let contentH = logicalHeight;
    let scaleX = 1;
    let scaleY = 1;
    let dpr = 1;
    let isMobile = false;
    let isForceLandscape = false;
    let orientationLockAttempted = false;
    let activePointerId = null;
    const bleed = { left: 0, right: 0, top: 0, bottom: 0 };

    function saveNowSafe() {
        try {
            if (typeof saveNow === "function") {
                saveNow();
            }
        } catch {
            // Bỏ qua nếu runtime đã đóng khi thoát trang
        }
    }

    function readSafeAreaInsets() {
        if (window.__milkTeaMockSafeArea) {
            const m = window.__milkTeaMockSafeArea;
            return {
                top: Number(m.top) || 0,
                right: Number(m.right) || 0,
                bottom: Number(m.bottom) || 0,
                left: Number(m.left) || 0
            };
        }
        if (!safeProbe) {
            return { top: 0, right: 0, bottom: 0, left: 0 };
        }
        const cs = window.getComputedStyle(safeProbe);
        return {
            top: parseFloat(cs.paddingTop) || 0,
            right: parseFloat(cs.paddingRight) || 0,
            bottom: parseFloat(cs.paddingBottom) || 0,
            left: parseFloat(cs.paddingLeft) || 0
        };
    }

    function getViewportBox() {
        const vv = window.visualViewport;
        const rawW = vv ? vv.width : window.innerWidth;
        const rawH = vv ? vv.height : window.innerHeight;
        const offsetLeft = vv ? vv.offsetLeft : 0;
        const offsetTop = vv ? vv.offsetTop : 0;

        const availW = Math.max(180, Math.round(rawW));
        const availH = Math.max(180, Math.round(rawH));
        const centerX = offsetLeft + availW / 2;
        const centerY = offsetTop + availH / 2;

        return { availW, availH, centerX, centerY };
    }

    function isMobileContext(availW, availH) {
        const minDim = Math.min(availW, availH);
        const coarsePointer = window.matchMedia && window.matchMedia("(pointer: coarse)").matches;
        const hasTouch = (navigator.maxTouchPoints || 0) > 0;
        return minDim <= 900 && (coarsePointer || hasTouch || minDim <= 600);
    }

    function tryLockLandscapeOrientation() {
        if (orientationLockAttempted) return;
        const { availW, availH } = getViewportBox();
        if (!isMobileContext(availW, availH)) return;
        orientationLockAttempted = true;

        try {
            if (screen.orientation && typeof screen.orientation.lock === "function") {
                const lockPromise = screen.orientation.lock("landscape");
                if (lockPromise && typeof lockPromise.catch === "function") {
                    lockPromise.catch(() => { /* Trình duyệt không hỗ trợ khóa ngoài fullscreen -> dùng fallback xoay CSS */ });
                }
            }
        } catch {
            // Bỏ qua nếu trình duyệt không hỗ trợ Screen Orientation API
        }
    }

    function resizeCanvas() {
        const { availW, availH, centerX, centerY } = getViewportBox();
        const rawSafe = readSafeAreaInsets();
        isMobile = isMobileContext(availW, availH);

        // Giới hạn dpr=1.5 trên mobile giúp giảm ~44% pixel GPU trên iPhone Retina mà chữ vẫn sắc nét
        dpr = Math.min(window.devicePixelRatio || 1, isMobile ? 1.5 : 2);

        // Trên mobile đang cầm dọc -> tự động xoay 90° ghim màn hình ngang, canvas phủ 100% cả tai thỏ & nút thoát
        isForceLandscape = availH > availW && isMobile;

        cssWidth = isForceLandscape ? availH : availW;
        cssHeight = isForceLandscape ? availW : availH;

        // Quy đổi vùng an toàn (tai thỏ/Dynamic Island + thanh vuốt thoát) sang hệ tọa độ ngang của canvas
        // Nội dung game nằm gọn trong vùng an toàn, còn 2 đầu tai thỏ/nút thoát được tô màu nền quán nối liền mượt mà!
        const notchBuffer = (val) => (val > 0 ? Math.ceil(val) + 4 : 0);
        const homeBuffer = (val) => (val > 0 ? Math.ceil(val) : 0);

        const padLeft = isForceLandscape ? notchBuffer(rawSafe.top) : notchBuffer(rawSafe.left);
        const padRight = isForceLandscape ? homeBuffer(rawSafe.bottom) : notchBuffer(rawSafe.right);
        const padTop = isForceLandscape ? homeBuffer(rawSafe.right) : homeBuffer(rawSafe.top);
        const padBottom = isForceLandscape ? homeBuffer(rawSafe.left) : homeBuffer(rawSafe.bottom);

        const safeW = Math.max(180, cssWidth - padLeft - padRight);
        const safeH = Math.max(180, cssHeight - padTop - padBottom);

        const maxContentRatio = isMobile ? 2.25 : 2.15;
        const minContentRatio = isMobile ? 1.30 : 1.45;
        contentW = safeW;
        contentH = safeH;
        const safeRatio = contentW / contentH;

        if (safeRatio > maxContentRatio) {
            contentW = Math.floor(contentH * maxContentRatio);
        } else if (safeRatio < minContentRatio) {
            contentH = Math.floor(contentW / minContentRatio);
        }

        contentX = padLeft + (safeW - contentW) / 2;
        contentY = padTop + (safeH - contentH) / 2;

        scaleX = contentW / logicalWidth;
        scaleY = contentH / logicalHeight;

        bleed.left = contentX / scaleX;
        bleed.right = Math.max(0, cssWidth - contentX - contentW) / scaleX;
        bleed.top = contentY / scaleY;
        bleed.bottom = Math.max(0, cssHeight - contentY - contentH) / scaleY;

        canvas.style.width = `${cssWidth}px`;
        canvas.style.height = `${cssHeight}px`;

        if (isForceLandscape) {
            canvas.style.position = "fixed";
            canvas.style.left = `${centerX}px`;
            canvas.style.top = `${centerY}px`;
            canvas.style.transformOrigin = "center center";
            canvas.style.transform = "translate(-50%, -50%) rotate(90deg)";
        } else {
            canvas.style.position = "";
            canvas.style.left = "";
            canvas.style.top = "";
            canvas.style.transformOrigin = "";
            canvas.style.transform = "";
        }

        const targetPixelW = Math.max(1, Math.round(cssWidth * dpr));
        const targetPixelH = Math.max(1, Math.round(cssHeight * dpr));
        if (canvas.width !== targetPixelW || canvas.height !== targetPixelH) {
            canvas.width = targetPixelW;
            canvas.height = targetPixelH;
        }

        window.__milkTeaViewportDebug = {
            isForceLandscape,
            isMobile,
            cssWidth,
            cssHeight,
            contentX,
            contentY,
            contentW,
            contentH,
            padLeft,
            padRight,
            padTop,
            padBottom,
            availW,
            availH,
            scaleX,
            scaleY,
            dpr
        };
    }

    function scheduleOrientationResize() {
        resizeCanvas();
        window.setTimeout(resizeCanvas, 120);
        window.setTimeout(resizeCanvas, 320);
    }

    resizeCanvas();
    window.addEventListener("resize", resizeCanvas);
    window.addEventListener("orientationchange", scheduleOrientationResize);
    if (window.visualViewport) {
        window.visualViewport.addEventListener("resize", resizeCanvas);
        window.visualViewport.addEventListener("scroll", resizeCanvas);
    }

    const input = {
        x: 0,
        y: 0,
        isDown: false,
        justPressed: false,
        justReleased: false
    };

    function updatePointerCoords(ev, clampToBounds) {
        const rect = canvas.getBoundingClientRect();
        if (rect.width <= 0 || rect.height <= 0) return;

        const u = (ev.clientX - rect.left) / rect.width;
        const v = (ev.clientY - rect.top) / rect.height;

        // Khi xoay 90° theo chiều kim đồng hồ: màn hình (u, v) ánh xạ ngược vào hệ tọa độ canvas (v * cssW, (1 - u) * cssH)
        const canvasX = (isForceLandscape ? v : u) * cssWidth;
        const canvasY = (isForceLandscape ? (1 - u) : v) * cssHeight;

        const normX = (canvasX - contentX) / scaleX;
        const normY = (canvasY - contentY) / scaleY;

        if (clampToBounds) {
            input.x = Math.max(0, Math.min(logicalWidth, normX));
            input.y = Math.max(0, Math.min(logicalHeight, normY));
        } else {
            input.x = normX;
            input.y = normY;
        }
    }

    canvas.addEventListener("pointerdown", (ev) => {
        ev.preventDefault();
        audio.unlock();
        tryLockLandscapeOrientation();
        if (activePointerId !== null && activePointerId !== ev.pointerId) {
            return;
        }
        activePointerId = ev.pointerId;
        updatePointerCoords(ev, false);
        input.isDown = true;
        input.justPressed = true;
        if (canvas.setPointerCapture) {
            try { canvas.setPointerCapture(ev.pointerId); } catch { /* ignore */ }
        }
    });

    canvas.addEventListener("pointermove", (ev) => {
        if (activePointerId !== null && activePointerId !== ev.pointerId) {
            return;
        }
        updatePointerCoords(ev, true);
    });

    function handlePointerEnd(ev) {
        if (activePointerId !== null && activePointerId !== ev.pointerId) {
            return;
        }
        activePointerId = null;
        audio.unlock();
        updatePointerCoords(ev, true);
        if (input.isDown) {
            input.isDown = false;
            input.justReleased = true;
        }
    }

    canvas.addEventListener("pointerup", handlePointerEnd);
    canvas.addEventListener("pointercancel", handlePointerEnd);
    canvas.addEventListener("contextmenu", (ev) => ev.preventDefault());

    if (activeLoopId) {
        cancelAnimationFrame(activeLoopId);
        activeLoopId = 0;
    }

    let lastTime = performance.now();
    let lastStepTime = 0;

    function tick(now) {
        if (document.hidden) {
            activeLoopId = 0;
            return;
        }

        // Điều tiết nhịp render (~45 FPS mobile / ~60 FPS desktop) tránh iPhone ProMotion 120Hz gây quá tải GC/treo Safari
        // Luôn xử lý tức thì (0ms trễ) khi người chơi vừa chạm hoặc nhả tay!
        const minFrameMs = isMobile ? 22 : 15.5;
        const hasImmediateInput = input.justPressed || input.justReleased;
        if (!hasImmediateInput && lastStepTime > 0 && (now - lastStepTime) < minFrameMs) {
            activeLoopId = requestAnimationFrame(tick);
            return;
        }

        const rawDelta = (now - lastTime) / 1000;
        lastTime = now;
        lastStepTime = now;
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
        ctx.setTransform(
            scaleX * dpr, 0,
            0, scaleY * dpr,
            contentX * dpr, contentY * dpr
        );
        executeCommands(ctx, payload.commands || [], logicalWidth, logicalHeight, bleed);

        audio.setMuted(Boolean(payload.isMuted));
        audio.syncMusic(payload.musicTrackId, payload.isMusicPlaying, payload.musicYouTubeVideoId);
        if (!payload.isMuted && payload.soundEvents) {
            for (let i = 0; i < payload.soundEvents.length; i++) {
                audio.play(payload.soundEvents[i]);
            }
        }

        activeLoopId = requestAnimationFrame(tick);
    }

    // Tự động lưu tức thì tiến trình giữa ngày & tạm dừng vòng lặp rAF khi ẩn tab / thoát app / khóa màn hình iPhone
    document.addEventListener("visibilitychange", () => {
        if (document.hidden) {
            saveNowSafe();
            if (activeLoopId) {
                cancelAnimationFrame(activeLoopId);
                activeLoopId = 0;
            }
        } else {
            lastTime = performance.now();
            lastStepTime = 0;
            if (!activeLoopId) {
                activeLoopId = requestAnimationFrame(tick);
            }
        }
    });
    window.addEventListener("pagehide", saveNowSafe);
    window.addEventListener("beforeunload", saveNowSafe);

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
