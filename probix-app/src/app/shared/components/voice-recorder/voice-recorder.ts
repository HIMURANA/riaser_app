import { Component, OnDestroy, model, signal } from '@angular/core';
import { ButtonModule } from 'primeng/button';

/** Same limit as the server (LeadVoiceNoteStorage.MaxBytes). */
const MAX_BYTES = 15 * 1024 * 1024;

/**
 * Optional voice note: record from the microphone (or pick an audio file), listen to it, discard it.
 * Two-way bound `value` is the recording (Blob) or null. Recording stops by itself after `maxSeconds`.
 */
@Component({
    selector: 'app-voice-recorder',
    imports: [ButtonModule],
    template: `
        <div class="flex flex-col gap-2">
            @if (recording()) {
                <div class="flex items-center gap-3">
                    <span class="inline-block w-3 h-3 rounded-full bg-red-500 animate-pulse"></span>
                    <span class="text-sm font-medium">Recording… {{ clock(seconds()) }}</span>
                    <p-button label="Stop" icon="pi pi-stop-circle" severity="danger" size="small" (onClick)="stop()" />
                </div>
            } @else if (url()) {
                <div class="flex items-center gap-2">
                    <audio [src]="url()" controls class="flex-1 min-w-0 h-10"></audio>
                    <p-button icon="pi pi-trash" severity="secondary" [text]="true" [rounded]="true" ariaLabel="Remove voice note" (onClick)="clear()" />
                </div>
            } @else {
                <div class="flex items-center gap-2 flex-wrap">
                    <p-button label="Record voice" icon="pi pi-microphone" severity="secondary" [outlined]="true" size="small" (onClick)="record()" />
                    <p-button label="Choose audio file" icon="pi pi-upload" severity="secondary" [text]="true" size="small" (onClick)="picker.click()" />
                    <input #picker type="file" accept="audio/*" class="hidden" (change)="pick($event)" />
                </div>
            }
            @if (error()) {
                <small class="text-red-500">{{ error() }}</small>
            }
        </div>
    `
})
export class VoiceRecorder implements OnDestroy {
    value = model<Blob | null>(null);
    maxSeconds = 300;

    recording = signal(false);
    seconds = signal(0);
    url = signal<string | null>(null);
    error = signal<string | null>(null);

    private recorder: MediaRecorder | null = null;
    private stream: MediaStream | null = null;
    private chunks: Blob[] = [];
    private timer: ReturnType<typeof setInterval> | null = null;

    clock = (s: number) => `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`;

    async record() {
        this.error.set(null);
        if (!navigator.mediaDevices?.getUserMedia || typeof MediaRecorder === 'undefined') {
            this.error.set('This browser cannot record. Choose an audio file instead.');
            return;
        }
        try {
            this.stream = await navigator.mediaDevices.getUserMedia({ audio: true });
        } catch {
            this.error.set('Microphone access was refused. Allow it in the browser, or choose an audio file.');
            return;
        }
        // Chrome / Firefox record webm (opus), Safari mp4: let the browser pick what it supports.
        const type = ['audio/webm;codecs=opus', 'audio/webm', 'audio/mp4', 'audio/ogg'].find((t) => MediaRecorder.isTypeSupported(t));
        this.recorder = new MediaRecorder(this.stream, type ? { mimeType: type } : undefined);
        this.chunks = [];
        this.recorder.ondataavailable = (e) => {
            if (e.data.size > 0) this.chunks.push(e.data);
        };
        this.recorder.onstop = () => {
            const blob = new Blob(this.chunks, { type: this.recorder?.mimeType || type || 'audio/webm' });
            this.releaseMic();
            this.set(blob);
        };
        this.recorder.start(1000);
        this.seconds.set(0);
        this.recording.set(true);
        this.timer = setInterval(() => {
            this.seconds.update((s) => s + 1);
            if (this.seconds() >= this.maxSeconds) this.stop();
        }, 1000);
    }

    stop() {
        if (this.timer) clearInterval(this.timer);
        this.timer = null;
        this.recording.set(false);
        if (this.recorder?.state === 'recording') this.recorder.stop();
    }

    pick(event: Event) {
        const input = event.target as HTMLInputElement;
        const file = input.files?.[0];
        input.value = '';
        if (!file) return;
        if (!file.type.startsWith('audio/') && !/\.(webm|ogg|mp3|wav|m4a|aac)$/i.test(file.name)) {
            this.error.set('Choose an audio file (MP3, M4A, WAV, OGG or WEBM).');
            return;
        }
        this.error.set(null);
        this.set(file);
    }

    clear() {
        this.set(null);
        this.error.set(null);
    }

    private set(blob: Blob | null) {
        if (blob && blob.size > MAX_BYTES) {
            this.error.set('The voice note is too large (maximum 15 MB).');
            blob = null;
        }
        const old = this.url();
        if (old) URL.revokeObjectURL(old);
        this.url.set(blob ? URL.createObjectURL(blob) : null);
        this.value.set(blob);
    }

    private releaseMic() {
        this.stream?.getTracks().forEach((t) => t.stop());
        this.stream = null;
    }

    ngOnDestroy() {
        if (this.timer) clearInterval(this.timer);
        if (this.recorder?.state === 'recording') {
            this.recorder.onstop = null;
            this.recorder.stop();
        }
        this.releaseMic();
        const u = this.url();
        if (u) URL.revokeObjectURL(u);
    }
}
