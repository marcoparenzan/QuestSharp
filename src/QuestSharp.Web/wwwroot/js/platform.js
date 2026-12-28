import { RoomPainter } from './room-painter.js';

// Input and frame loop of QuestSharp platform rooms; the drawing is in room-painter.js.
// The simulation is in C#; this loop asks it for one frame at a time and draws the answer.

const KEYS = {
    ArrowLeft: 'left', a: 'left', ArrowRight: 'right', d: 'right',
    ' ': 'jump', ArrowUp: 'jump', w: 'jump', e: 'use',
};

class Controls {
    constructor() {
        this.held = new Set();
        this.tapped = new Set();   // pressed since the last frame, so a quick tap is not lost
        this.down = e => {
            const key = KEYS[e.key.length === 1 ? e.key.toLowerCase() : e.key];
            if (!key || e.ctrlKey || e.altKey || e.metaKey || e.target.closest?.('input, textarea, select')) return;
            if (e.key === ' ' && e.target.closest?.('button')) return;
            e.preventDefault();
            this.held.add(key);
            this.tapped.add(key);
        };
        this.up = e => this.held.delete(KEYS[e.key.length === 1 ? e.key.toLowerCase() : e.key]);
        this.blur = () => this.held.clear();
        window.addEventListener('keydown', this.down);
        window.addEventListener('keyup', this.up);
        window.addEventListener('blur', this.blur);
    }

    read() {
        const now = key => this.held.has(key) || this.tapped.has(key);
        const state = [now('left'), now('right'), now('jump'), now('use')];
        this.tapped.clear();
        return state;
    }

    dispose() {
        window.removeEventListener('keydown', this.down);
        window.removeEventListener('keyup', this.up);
        window.removeEventListener('blur', this.blur);
    }
}

export function create(canvas, host) {
    const controls = new Controls();
    const painter = new RoomPainter(canvas.getContext('2d'));
    let pointer = null, last = performance.now(), running = true;

    // the canvas keeps its 960x600 aspect inside its box (object-fit: contain)
    const logical = e => {
        const r = canvas.getBoundingClientRect();
        const scale = Math.min(r.width / canvas.width, r.height / canvas.height);
        return {
            x: (e.clientX - r.left - (r.width - canvas.width * scale) / 2) / scale,
            y: (e.clientY - r.top - (r.height - canvas.height * scale) / 2) / scale,
        };
    };
    canvas.onpointermove = e => pointer = logical(e);
    canvas.onpointerleave = () => pointer = null;
    canvas.onpointerdown = e => {
        const p = logical(e);
        if (e.button !== 0 || p.x < 0 || p.x > canvas.width || p.y < 0 || p.y > canvas.height) return;
        document.activeElement?.blur();   // so that the keys move the player again
        host.invokeMethodAsync('Click', p.x, p.y);
    };

    async function loop(now) {
        if (!running) return;
        const seconds = Math.max(0, now - last) / 1000;
        last = now;
        try {
            const frame = await host.invokeMethodAsync('Step', seconds, ...controls.read());
            if (frame) {
                painter.time = now / 1000;
                canvas.toggleAttribute('data-target', painter.draw(frame, pointer));
            }
        } catch (error) {
            running = false;
            console.error(error);
            return;
        }
        requestAnimationFrame(loop);
    }
    requestAnimationFrame(loop);

    return {
        stop() {
            running = false;
            controls.dispose();
            canvas.removeAttribute('data-target');
            canvas.onpointermove = canvas.onpointerleave = canvas.onpointerdown = null;
        },
    };
}

export function scrollToEnd(element) {
    if (element) element.scrollTop = element.scrollHeight;
}
