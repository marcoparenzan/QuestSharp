// All positions are in the same 960 × 600 coordinate space as the simulation.
const W = 960;
const H = 600;
const BACKDROPS = new Map([
    ['station-lab', { rail: '#86cfd3', lamp: '#91f5dd' }],
    ['station-server', { rail: '#aaa6dd', lamp: '#f1bf75' }],
]);
const DEFAULT_LIGHT = { rail: '#92abbc', lamp: '#80e7d5' };

export class RoomPainter {
    constructor(context) {
        this.g = context;
        this.time = 0;
        this.reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
        this.images = new Map();
        this.wall = context.createLinearGradient(0, 0, 0, H);
        this.wall.addColorStop(0, '#111827');
        this.wall.addColorStop(.55, '#263849');
        this.wall.addColorStop(1, '#101725');
    }

    box(x, y, w, h, color) {
        this.g.fillStyle = color;
        this.g.fillRect(x, y, w, h);
    }

    shape(color, ...points) {
        const g = this.g;
        g.fillStyle = color;
        g.beginPath();
        g.moveTo(...points[0]);
        for (const point of points.slice(1)) g.lineTo(...point);
        g.closePath();
        g.fill();
    }

    panel(x, y, w, h, fill, bevel) {
        this.box(x, y, w, h, '#080d18');
        this.box(x + 2, y + 2, w - 4, h - 4, fill);
        this.box(x + 2, y + 2, w - 4, 2, bevel);
        this.box(x + 2, y + 4, 2, h - 6, bevel);
        this.box(x + 4, y + h - 4, w - 6, 2, '#141d2a');
    }

    lamp(x, y, width, color) {
        this.g.save();
        this.g.shadowBlur = 10;
        this.g.shadowColor = color;
        this.box(x, y, width, 3, color);
        this.g.restore();
    }

    background(key) {
        if (BACKDROPS.has(key)) {
            let image = this.images.get(key);
            if (!image) {
                image = new Image();
                image.src = new URL(`../art/${key}.webp`, import.meta.url).href;
                this.images.set(key, image);
            }
            if (image.complete && image.naturalWidth) {
                this.g.drawImage(image, 0, 0, W, H);
                return;
            }
        }

        this.box(0, 0, W, H, this.wall);
        this.box(0, 84, W, 18, '#131c2a');
        this.box(0, 84, W, 3, '#344252');
        for (let x = 28; x < W; x += 160) {
            this.box(x, 0, 16, H, '#141e2b');
            this.box(x + 3, 0, 2, H, '#344355');
            this.panel(x + 35, 155, 94, 290, '#1d2b3b', '#304053');
            for (let y = 172; y < 218; y += 7) this.box(x + 46, y, 72, 2, '#141f2e');
            this.box(x + 54, 91, 56, 3, '#607f90');
        }
    }

    platform({ x, y, width }, { rail, lamp }) {
        // The highlight sits on the exact landing line. All structural depth is underneath.
        this.box(x + 1, y + 3, width, 21, 'rgba(0, 0, 0, .35)');
        this.box(x, y, width, 17, '#101725');
        this.box(x, y, width, 2, rail);
        this.box(x, y + 2, width, 3, '#3c5365');
        this.box(x, y + 6, width, 7, '#253647');
        this.box(x, y + 14, width, 1, '#41516b');
        for (let anchor = x + 24; anchor + 16 <= x + width; anchor += 56) {
            this.box(anchor, y + 7, 16, 5, '#141f30');
            this.box(anchor + 2, y + 8, 2, 2, '#6d8396');
            this.box(anchor + 12, y + 8, 2, 2, '#6d8396');
        }
        if (width >= 28) {
            for (const end of [x, x + width - 14]) {
                this.box(end, y + 2, 14, 14, '#45576a');
                this.lamp(end + 3, y + 6, 8, lamp);
            }
        }
    }

    shadow(x, y, width) {
        const g = this.g;
        g.fillStyle = 'rgba(2, 5, 12, .5)';
        g.beginPath();
        g.ellipse(x, y - 1, width / 2, 3, 0, 0, Math.PI * 2);
        g.fill();
    }

    door({ x, y, state, style }) {
        const open = state === 'open';
        const color = open ? '#85ffd0' : '#ff8273';
        this.panel(x - 29, y - 89, 58, 89, '#394959', '#8494a2');
        this.box(x - 21, y - 73, 42, 73, '#090e18');
        this.box(x - 18, y - 70, 36, 70, open ? '#111b2b' : '#465468');
        if (open) {
            this.shape('#26384a', [x - 18, y], [x - 7, y - 22], [x + 7, y - 22], [x + 18, y]);
            this.box(x - 18, y - 67, 2, 52, '#569ea0');
            this.box(x + 16, y - 67, 2, 52, '#569ea0');
        } else {
            this.box(x - 18, y - 69, 36, 3, '#718394');
            this.box(x - 18, y - 49, 36, 2, '#29384a');
            this.box(x - 18, y - 18, 36, 2, '#29384a');
            this.box(x - 1, y - 70, 2, 70, '#212c3c');
            this.box(x + 1, y - 66, 2, 62, '#566779');
        }
        if (style === 'vault' && !open) {
            this.panel(x - 12, y - 45, 24, 18, '#263549', '#9c8b73');
            for (let key = -7; key < 8; key += 6) this.box(x + key, y - 34, 3, 2, '#92a0a9');
            this.box(x - 8, y - 40, 16, 3, color);
        }
        this.lamp(x - 9, y - 81, 18, color);
        this.box(x - 26, y - 21, 4, 17, '#ad8e61');
        this.box(x + 22, y - 21, 4, 17, '#ad8e61');
    }

    furniture({ x, y, style, state, progress }) {
        const searched = state === 'searched';
        const metal = searched ? '#475362' : '#687987';
        const bevel = searched ? '#768595' : '#a9bec6';
        this.shadow(x, y, 58);
        if (style === 'desk') {
            this.panel(x - 28, y - 29, 8, 29, metal, bevel);
            this.panel(x + 14, y - 29, 14, 29, metal, bevel);
            this.panel(x - 33, y - 36, 66, 10, metal, bevel);
            this.box(x + 17, y - 21, 7, 2, '#172535');
            this.box(x - 19, y - 43, 26, 7, searched ? '#829098' : '#dfd9bd');
            this.box(x - 17, y - 42, 17, 1, '#857d67');
            this.box(x - 9, y - 45, 13, 2, '#ab995f');
        } else if (style === 'shelf') {
            this.panel(x - 28, y - 70, 56, 70, metal, bevel);
            const spines = searched ? ['#6b6d79', '#74685e', '#626e7c'] : ['#b98877', '#c4ae79', '#73a6b8'];
            for (let row = 0; row < 3; row++) {
                const top = y - 64 + row * 21;
                this.box(x - 23, top, 46, 18, '#192534');
                for (let i = 0; i < 6; i++) {
                    const height = 11 + (i * 3 + row * 2) % 6;
                    this.box(x - 20 + i * 7, top + 18 - height, 5, height, spines[(i + row) % spines.length]);
                    this.box(x - 19 + i * 7, top + 14, 3, 2, '#3a4651');
                }
            }
        } else if (style === 'sofa') {
            const cushion = searched ? '#59475b' : '#8c596b';
            this.panel(x - 34, y - 40, 68, 34, cushion, '#a4818b');
            this.box(x - 1, y - 36, 2, 16, '#3d3346');
            this.panel(x - 38, y - 21, 76, 17, cushion, '#a4818b');
            this.box(x - 31, y - 4, 6, 4, metal);
            this.box(x + 25, y - 4, 6, 4, metal);
        } else {
            this.panel(x - 23, y - 65, 46, 65, metal, bevel);
            for (let drawer = 0; drawer < 3; drawer++) {
                const top = y - 59 + drawer * 18;
                this.panel(x - 18, top, 36, 17, metal, bevel);
                this.box(x - 6, top + 7, 12, 4, '#243647');
                this.box(x - 4, top + 7, 8, 1, '#c2c9c1');
            }
        }
        if (progress > 0) {
            this.panel(x - 27, y - 82, 54, 8, '#273242', '#dabb78');
            this.box(x - 24, y - 79, Math.floor(48 * Math.min(1, progress)), 3, '#ffdc89');
        }
    }

    device({ x, y, style }) {
        const blink = Math.floor(this.time * 2) % 2 === 0;
        this.shadow(x, y, 48);
        if (style === 'microwave') {
            this.box(x - 22, y - 3, 6, 3, '#283440');
            this.box(x + 16, y - 3, 6, 3, '#283440');
            this.panel(x - 29, y - 36, 58, 34, '#909a9b', '#d9d8c7');
            this.panel(x - 24, y - 30, 30, 22, '#273340', '#5a6873');
            this.shape('#3e5061', [x - 21, y - 26], [x - 7, y - 26], [x - 17, y - 12], [x - 21, y - 12]);
            this.box(x + 9, y - 29, 17, 9, '#1a2934');
            this.g.font = '6px monospace';
            this.g.fillStyle = blink ? '#aef2ae' : '#75a68c';
            this.g.fillText('00:00', x + 9, y - 22);
            this.box(x + 13, y - 16, 9, 3, '#485660');
            this.box(x + 13, y - 11, 9, 3, '#485660');
            return;
        }
        this.panel(x - 17, y - 24, 34, 24, '#4b5e70', '#9ca7a9');
        this.panel(x - 27, y - 62, 54, 42, '#707786', '#c9c4b5');
        this.panel(x - 22, y - 57, 44, 30, '#11342f', '#4b615f');
        for (let i = 0; i < 4; i++) this.box(x - 17, y - 51 + i * 5, 13 + (i * 13) % 18, 2, '#7ce4aa');
        if (blink) this.lamp(x + 9, y - 34, 5, '#9bffc5');
        this.shape('#849399', [x - 16, y - 19], [x + 16, y - 19], [x + 24, y - 12], [x - 24, y - 12]);
        for (let key = -14; key < 15; key += 5) this.box(x + key, y - 16, 3, 2, '#344759');
    }

    robot({ x, y, facing, state, style }) {
        const compact = style === 'cleaner';
        const stopped = state === 'stopped';
        const paint = stopped ? '#515d68' : compact ? '#a78d60' : '#854856';
        const edge = stopped ? '#88949a' : compact ? '#d2bd8c' : '#e09896';
        const g = this.g;
        this.shadow(x, y, 48);
        g.save();
        g.translate(x, y);
        g.scale(facing, 1);
        if (style === 'drone') {
            this.drone(stopped);
            g.restore();
            return;
        }
        this.panel(-21, -13, 42, 13, '#343c48', '#79838d');
        for (let wheel = -16; wheel <= 16; wheel += 8) {
            this.box(wheel - 2, -8, 5, 5, '#101828');
            this.box(wheel - 1, -7, 2, 2, '#738396');
        }
        if (compact) {
            this.shape('#111925', [-23, -11], [-23, -22], [-13, -31], [13, -31], [23, -22], [23, -11]);
            this.shape(paint, [-20, -14], [-20, -21], [-12, -28], [12, -28], [20, -21], [20, -14]);
            this.box(-11, -28, 22, 2, edge);
            this.box(-18, -19, 10, 4, '#5d5547');
            this.box(7, -24, 12, 7, '#29323c');
            this.lamp(10, -22, 7, stopped ? '#748482' : '#ffe391');
        } else {
            this.panel(-19, -36, 38, 24, paint, edge);
            this.box(-13, -29, 11, 11, '#492f3c');
            this.box(-11, -27, 7, 2, '#b2747c');
            this.box(-5, -42, 10, 6, '#758496');
            this.panel(-13, -56, 27, 15, '#525166', '#a8a9b5');
            this.box(1, -52, 12, 6, '#1f2332');
            this.lamp(4, -51, 7, stopped ? '#768487' : '#ff887a');
            this.box(14, -33, 7, 16, '#b06d70');
        }
        g.restore();
    }

    drone(stopped) {
        const bob = stopped || this.reducedMotion.matches ? 0 : Math.round(Math.sin(this.time * 6) * 2);
        this.g.translate(0, stopped ? 14 : bob);
        this.shape('#151a2a', [-28, -35], [-16, -45], [13, -45], [28, -34], [22, -24], [-23, -24]);
        this.shape(stopped ? '#65727f' : '#8b7896', [-24, -35], [-14, -42], [12, -42], [24, -34], [19, -28], [-20, -28]);
        this.box(-11, -42, 21, 2, '#c6b5cb');
        this.panel(-11, -38, 29, 11, '#172838', '#545b6e');
        this.lamp(6, -34, 8, stopped ? '#677884' : '#ff867a');
        for (const x of [-19, 12]) {
            this.box(x, -25, 8, 4, '#545566');
            if (!stopped) this.lamp(x + 1, -21, 6, '#aa9fff');
        }
    }

    player(p) {
        const stride = p.walking && !p.airborne ? Math.sin(this.time * 16) : 0;
        const bob = Math.round(Math.abs(stride) * 2);
        const g = this.g;
        if (!p.airborne) this.shadow(p.x, p.y, 36);
        g.save();
        g.translate(Math.round(p.x), Math.round(p.y));
        g.scale(p.facing, 1);
        this.leg(p.airborne ? -8 : Math.round(-stride * 10), p.airborne ? -10 : Math.round(-Math.max(0, stride) * 4), '#425573');
        this.leg(p.airborne ? 12 : Math.round(stride * 10), p.airborne ? -4 : Math.round(Math.min(0, stride) * 4), '#7795b1');
        g.translate(0, -bob);
        this.panel(-13, -47, 24, 27, '#526d87', '#96b5c5');
        this.box(-16, -43, 6, 17, '#374c6a');
        this.box(-15, -41, 3, 9, '#d89463');
        this.box(-9, -42, 15, 8, '#2c3c54');
        this.box(-5, -40, 8, 2, '#a2f9ef');
        this.box(-11, -24, 21, 3, '#252f48');
        this.box(2, -24, 5, 3, '#d0a878');
        const arm = Math.round(stride * 5);
        this.panel(6 - arm, -42, 8, 17, '#708fa8', '#b6c8cf');
        this.box(8 - arm, -27, 5, 4, '#d8a179');
        this.shape('#253148', [-11, -48], [-11, -60], [-5, -66], [7, -66], [14, -60], [14, -50], [8, -46]);
        this.shape('#9cacb9', [-8, -54], [-8, -60], [-4, -64], [6, -64], [11, -59], [1, -56]);
        this.box(-3, -58, 17, 7, '#122a41');
        this.box(2, -57, 12, 3, '#8ef3e8');
        this.box(9, -51, 4, 3, '#e3b18d');
        g.restore();
    }

    leg(x, y, color) {
        this.shape('#222e45', [-9, -24], [8, -24], [x + 5, y - 6], [x - 6, y - 6]);
        this.shape(color, [-5, -22], [5, -22], [x + 3, y - 6], [x - 4, y - 6]);
        this.box(x - 6, y - 7, 15, 7, '#202e42');
        this.box(x + 2, y - 6, 7, 2, '#88a4b9');
    }

    label(s) {
        const g = this.g;
        g.font = '600 13px monospace';
        const width = Math.min(W - 8, Math.ceil(g.measureText(s.label).width) + 22);
        const x = Math.max(4, Math.min(W - width - 4, s.x - width / 2));
        const y = Math.max(4, s.y - 120);
        this.panel(x, y, width, 24, '#172536', '#c6a873');
        g.fillStyle = '#ffde9e';
        g.textAlign = 'center';
        g.fillText(s.label, x + width / 2, y + 16, width - 12);
        g.textAlign = 'left';
    }

    highlight(s) {
        const left = Math.max(2, s.x - 34);
        const right = Math.min(W - 2, s.x + 34);
        const top = Math.max(2, s.y - 88);
        const bottom = Math.min(H - 2, s.y + 2);
        const g = this.g;
        g.beginPath();
        g.moveTo(left, top + 8); g.lineTo(left, top); g.lineTo(left + 8, top);
        g.moveTo(right - 8, top); g.lineTo(right, top); g.lineTo(right, top + 8);
        g.moveTo(right, bottom - 8); g.lineTo(right, bottom); g.lineTo(right - 8, bottom);
        g.moveTo(left + 8, bottom); g.lineTo(left, bottom); g.lineTo(left, bottom - 8);
        g.strokeStyle = '#0a121b';
        g.lineWidth = 4;
        g.stroke();
        g.strokeStyle = '#ffdb9d';
        g.lineWidth = 2;
        g.stroke();
    }

    draw(frame, pointer) {
        this.background(frame.backdrop);
        const light = BACKDROPS.get(frame.backdrop) ?? DEFAULT_LIGHT;
        for (const platform of frame.platforms) this.platform(platform, light);
        for (const sprite of frame.sprites) this[sprite.kind](sprite);
        this.player(frame.player);
        const hovered = pointer && frame.sprites.findLast(s =>
            Math.abs(pointer.x - s.x) <= 32 && pointer.y <= s.y && pointer.y >= s.y - 80);
        if (hovered) {
            this.highlight(hovered);
            this.label(hovered);
        }
        return Boolean(hovered);
    }
}
