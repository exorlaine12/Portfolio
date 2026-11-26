// Galaxy background: twinkling stars, glitter sparkles, shooting stars
// and a sparkle trail that follows the cursor / finger.
(function() {
    var reduce = window.matchMedia && matchMedia('(prefers-reduced-motion: reduce)').matches;
    var canvas = document.createElement('canvas');
    canvas.id = 'galaxy';
    canvas.setAttribute('aria-hidden', 'true');
    document.body.insertBefore(canvas, document.body.firstChild);
    var ctx = canvas.getContext('2d');

    var W, H, DPR, stars = [], trail = [], shooters = [];
    var COLORS = ['255,255,255', '214,196,255', '255,155,216', '143,211,255', '255,226,122'];

    function resize() {
        DPR = Math.min(window.devicePixelRatio || 1, 2);
        W = window.innerWidth; H = window.innerHeight;
        canvas.width = W * DPR; canvas.height = H * DPR;
        ctx.setTransform(DPR, 0, 0, DPR, 0, 0);
        var count = Math.min(Math.floor(W * H / 5500), 320);
        stars = [];
        for (var i = 0; i < count; i++) {
            var big = Math.random() < 0.08;           // "glitter" stars with a cross shine
            stars.push({
                x: Math.random() * W, y: Math.random() * H,
                r: big ? Math.random() * 1.6 + 1.6 : Math.random() * 1.2 + 0.3,
                c: COLORS[(Math.random() * COLORS.length) | 0],
                p: Math.random() * Math.PI * 2,
                s: Math.random() * 0.03 + 0.008,
                d: Math.random() * 0.5 + 0.1,          // parallax depth
                big: big
            });
        }
    }

    function sparkle(x, y, r, a, c) {
        ctx.globalAlpha = a;
        ctx.fillStyle = 'rgb(' + c + ')';
        ctx.shadowColor = 'rgb(' + c + ')';
        ctx.shadowBlur = r * 6;
        ctx.beginPath(); ctx.arc(x, y, r, 0, 6.2832); ctx.fill();
        ctx.shadowBlur = 0;
        ctx.strokeStyle = 'rgba(' + c + ',' + (a * 0.8) + ')';
        ctx.lineWidth = 0.8;
        ctx.beginPath();
        ctx.moveTo(x - r * 4, y); ctx.lineTo(x + r * 4, y);
        ctx.moveTo(x, y - r * 4); ctx.lineTo(x, y + r * 4);
        ctx.stroke();
    }

    function frame() {
        ctx.clearRect(0, 0, W, H);
        var sy = window.scrollY || 0;

        stars.forEach(function(s) {
            s.p += s.s;
            var a = 0.35 + 0.65 * Math.abs(Math.sin(s.p));
            var y = ((s.y - sy * s.d * 0.25) % H + H) % H;
            if (s.big) { sparkle(s.x, y, s.r, a, s.c); }
            else {
                ctx.globalAlpha = a;
                ctx.fillStyle = 'rgb(' + s.c + ')';
                ctx.beginPath(); ctx.arc(s.x, y, s.r, 0, 6.2832); ctx.fill();
            }
        });

        // shooting stars
        if (Math.random() < 0.004 && shooters.length < 2) {
            shooters.push({ x: Math.random() * W * 0.8 + W * 0.2, y: Math.random() * H * 0.4, l: 0 });
        }
        shooters = shooters.filter(function(m) {
            m.x -= 11; m.y += 5; m.l++;
            var g = ctx.createLinearGradient(m.x, m.y, m.x + 120, m.y - 55);
            g.addColorStop(0, 'rgba(255,255,255,1)');
            g.addColorStop(1, 'rgba(160,125,255,0)');
            ctx.globalAlpha = Math.max(0, 1 - m.l / 70);
            ctx.strokeStyle = g; ctx.lineWidth = 2;
            ctx.beginPath(); ctx.moveTo(m.x, m.y); ctx.lineTo(m.x + 120, m.y - 55); ctx.stroke();
            return m.l < 70;
        });

        // cursor sparkle trail
        trail = trail.filter(function(t) {
            t.x += t.vx; t.y += t.vy; t.vy += 0.03; t.life -= 0.02;
            if (t.life <= 0) return false;
            sparkle(t.x, t.y, t.r * t.life, t.life, t.c);
            return true;
        });

        ctx.globalAlpha = 1;
        requestAnimationFrame(frame);
    }

    function addTrail(x, y) {
        for (var i = 0; i < 2; i++) {
            trail.push({
                x: x, y: y,
                vx: (Math.random() - 0.5) * 1.4, vy: (Math.random() - 0.5) * 1.4 - 0.4,
                r: Math.random() * 1.6 + 0.8, life: 1,
                c: COLORS[(Math.random() * COLORS.length) | 0]
            });
        }
        if (trail.length > 140) trail.splice(0, trail.length - 140);
    }

    var last = 0;
    window.addEventListener('pointermove', function(e) {
        var now = Date.now();
        if (now - last < 28 || reduce) return;
        last = now; addTrail(e.clientX, e.clientY);
    }, { passive: true });

    window.addEventListener('resize', resize);
    resize();
    if (reduce) { frame(); } else { requestAnimationFrame(frame); }
})();
