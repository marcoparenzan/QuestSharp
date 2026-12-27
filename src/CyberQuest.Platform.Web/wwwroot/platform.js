// Renderer and input of CyberQuest platform rooms. All art is drawn here: no image files.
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

class Painter {
    constructor(context) { this.g = context; this.time = 0; }

    box(x, y, w, h, fill, stroke) {
        this.g.fillStyle = fill;
        this.g.fillRect(x, y, w, h);
        if (!stroke) return;
        this.g.strokeStyle = stroke;
        this.g.lineWidth = 2;
        this.g.strokeRect(x + 1, y + 1, w - 2, h - 2);
    }

    background() {
        this.box(0, 0, 960, 600, '#090a1a');
        for (let x = 0; x < 960; x += 60) this.box(x, 0, 1, 600, '#141a3a');
        for (let y = 0; y < 600; y += 60) this.box(0, y, 960, 1, '#141a3a');
    }

    platform(p) {
        this.box(p.x, p.y, p.width, 12, '#232a55');
        this.box(p.x, p.y, p.width, 3, '#00f0ff');
        for (let x = p.x + 8; x < p.x + p.width - 8; x += 24) this.box(x, p.y + 6, 10, 3, '#3a4488');
    }

    door(s) {
        const open = s.state === 'open';
        this.box(s.x - 26, s.y - 84, 52, 84, '#3a3f66', '#8a93c8');
        this.box(s.x - 19, s.y - 76, 38, 76, open ? '#000' : '#555c8f');
        if (!open) this.box(s.x - 1, s.y - 76, 2, 76, '#20244a');
        this.box(s.x - 5, s.y - 82, 10, 4, open ? '#39ff88' : '#ff3355');
    }

    furniture(s) {
        const x = s.x, y = s.y, dim = s.state === 'searched';
        const body = dim ? '#3b3b4d' : '#5a4a86', edge = dim ? '#77778c' : '#c3a6ff';
        if (s.style === 'desk') {
            this.box(x - 34, y - 36, 68, 8, body, edge);
            this.box(x - 30, y - 28, 6, 28, body);
            this.box(x + 24, y - 28, 6, 28, body);
            this.box(x - 18, y - 44, 22, 8, '#e8e8f0');
        } else if (s.style === 'shelf') {
            this.box(x - 28, y - 70, 56, 70, body, edge);
            for (let row = 0; row < 3; row++)
                for (let i = 0; i < 6; i++)
                    this.box(x - 23 + i * 8, y - 64 + row * 22, 6, 16, ['#ff2d95', '#00f0ff', '#ffd23f'][(i + row) % 3]);
        } else if (s.style === 'sofa') {
            this.box(x - 36, y - 40, 72, 24, body, edge);
            this.box(x - 40, y - 24, 80, 24, body, edge);
        } else {
            this.box(x - 22, y - 64, 44, 64, body, edge);
            for (let i = 0; i < 3; i++) this.box(x - 8, y - 56 + i * 20, 16, 4, edge);
        }
        if (s.progress > 0) {
            this.box(x - 26, y - 84, 52, 8, '#000', '#ffd23f');
            this.box(x - 24, y - 82, 48 * Math.min(1, s.progress), 4, '#ffd23f');
        }
    }

    device(s) {
        const x = s.x, y = s.y, blink = Math.floor(this.time * 2) % 2 === 0;
        if (s.style === 'microwave') {
            this.box(x - 28, y - 36, 56, 36, '#8c90a8', '#dde');
            this.box(x - 22, y - 30, 32, 24, '#111');
            this.g.fillStyle = blink ? '#39ff88' : '#145c33';
            this.g.font = '10px monospace';
            this.g.fillText('00:00', x - 19, y - 15);
        } else {
            this.box(x - 16, y - 20, 32, 20, '#31365e');
            this.box(x - 26, y - 62, 52, 42, '#4a5080', '#9aa3e0');
            this.box(x - 20, y - 56, 40, 30, '#031a0c');
            for (let i = 0; i < 4; i++) this.box(x - 16, y - 52 + i * 6, 12 + ((i * 13) % 20), 2, '#39ff88');
            if (blink) this.box(x + 6, y - 34, 6, 3, '#39ff88');
        }
    }

    robot(s) {
        const x = s.x, y = s.y, stopped = s.state === 'stopped';
        this.box(x - 18, y - 36, 36, 26, stopped ? '#4a4d5c' : '#a8324a', stopped ? '#8b8fa3' : '#ff8095');
        this.box(x - 10, y - 50, 20, 14, stopped ? '#3a3d4a' : '#6d2233');
        this.box(x + (s.facing > 0 ? 1 : -9), y - 46, 8, 5, stopped ? '#222' : '#ffd23f');
        for (const wheel of [-12, 12]) {
            this.g.fillStyle = '#c8cbe0';
            this.g.beginPath();
            this.g.arc(x + wheel, y - 6, 6, 0, Math.PI * 2);
            this.g.fill();
        }
    }

    player(p) {
        const swing = p.walking && !p.airborne ? Math.sin(this.time * 14) * 8 : p.airborne ? 9 : 0;
        const g = this.g;
        g.save();
        g.translate(p.x, p.y);
        g.scale(p.facing, 1);
        g.strokeStyle = '#2b7cff';
        g.lineWidth = 6;
        g.beginPath();
        g.moveTo(0, -24); g.lineTo(swing, 0);
        g.moveTo(0, -24); g.lineTo(-swing, p.airborne ? -8 : 0);
        g.stroke();
        this.box(-8, -48, 16, 26, '#1b1f3f', '#00f0ff');
        this.box(-7, -63, 14, 14, '#f1c7a5');
        this.box(-8, -66, 16, 6, '#ff2d95');
        this.box(1, -58, 8, 3, '#00f0ff');
        g.restore();
    }

    label(s) {
        this.g.font = '13px monospace';
        const w = this.g.measureText(s.label).width + 10;
        this.box(s.x - w / 2, s.y - 106, w, 18, 'rgba(0,0,0,.85)');
        this.g.fillStyle = '#ffd23f';
        this.g.textAlign = 'center';
        this.g.fillText(s.label, s.x, s.y - 93);
        this.g.textAlign = 'left';
    }

    draw(frame, pointer) {
        this.background();
        frame.platforms.forEach(p => this.platform(p));
        frame.sprites.forEach(s => this[s.kind](s));
        this.player(frame.player);
        const hovered = pointer && frame.sprites.findLast(s => Math.abs(pointer.x - s.x) <= 32 && pointer.y <= s.y && pointer.y >= s.y - 80);
        if (hovered) this.label(hovered);
    }
}

export function create(canvas, host) {
    const controls = new Controls();
    const painter = new Painter(canvas.getContext('2d'));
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
        document.activeElement?.blur();   // so that the keys move the player again
        const p = logical(e);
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
                painter.draw(frame, pointer);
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
            canvas.onpointermove = canvas.onpointerleave = canvas.onpointerdown = null;
        },
    };
}

export function scrollToEnd(element) {
    if (element) element.scrollTop = element.scrollHeight;
}
