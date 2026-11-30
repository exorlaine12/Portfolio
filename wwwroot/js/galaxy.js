
// Interactive cosmic background: moving Milky Way, stars,
// shooting stars, cursor sparkles, and clickable asteroids.

(function () {
    'use strict';

    const reduceMotion = window.matchMedia &&
        window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    const canvas = document.createElement('canvas');
    canvas.id = 'galaxy';
    canvas.setAttribute('aria-hidden', 'true');

    document.body.insertBefore(canvas, document.body.firstChild);

    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    let W = 0, H = 0, DPR = 1, tick = 0;

    let stars = [];
    let trail = [];
    let shooters = [];
    let asteroids = [];

    const COLORS = [
        '255,255,255',
        '214,196,255',
        '255,155,216',
        '143,211,255',
        '255,226,122'
    ];

    // RESIZE CANVAS
    function resize() {
        DPR = Math.min(window.devicePixelRatio || 1, 2);

        W = window.innerWidth;
        H = window.innerHeight;

        canvas.width = Math.round(W * DPR);
        canvas.height = Math.round(H * DPR);

        canvas.style.width = W + 'px';
        canvas.style.height = H + 'px';

        ctx.setTransform(DPR, 0, 0, DPR, 0, 0);

        const count = Math.min(
            Math.floor(W * H / 4200),
            380
        );

        stars = [];

        for (let i = 0; i < count; i++) {
            const big = Math.random() < 0.09;

            stars.push({
                x: Math.random() * W,
                y: Math.random() * H,
                r: big
                    ? Math.random() * 1.7 + 1.4
                    : Math.random() * 1.2 + 0.25,
                c: COLORS[
                    (Math.random() * COLORS.length) | 0
                ],
                p: Math.random() * Math.PI * 2,
                s: Math.random() * 0.025 + 0.006,
                depth: Math.random() * 0.6 + 0.1,
                big
            });
        }
    }

    // MOVING MILKY WAY
    function drawMilkyWay() {
        ctx.save();

        ctx.translate(W * 0.51, H * 0.52);
        ctx.rotate(-0.43);

        const drift = Math.sin(tick * 0.002) * 24;

        const bandWidth = Math.max(W, H) * 1.65;

        const bandHeight = Math.max(
            125,
            Math.min(W, H) * 0.42
        );

        let glow = ctx.createRadialGradient(
            drift, 0, 8,
            drift, 0, bandHeight
        );

        glow.addColorStop(
            0,
            'rgba(255,220,255,0.16)'
        );

        glow.addColorStop(
            0.22,
            'rgba(177,137,255,0.13)'
        );

        glow.addColorStop(
            0.52,
            'rgba(91,104,255,0.075)'
        );

        glow.addColorStop(
            1,
            'rgba(90,80,190,0)'
        );

        ctx.fillStyle = glow;

        ctx.fillRect(
            -bandWidth / 2,
            -bandHeight,
            bandWidth,
            bandHeight * 2
        );

        // NEBULA CLOUDS
        for (let i = 0; i < 7; i++) {

            const y =
                Math.sin(tick * 0.0012 + i * 1.7) * 22 +
                (i - 3) * bandHeight * 0.105;

            const x =
                Math.cos(tick * 0.0008 + i) * 100;

            const radius =
                bandHeight * (0.22 + (i % 3) * 0.07);

            const cloud = ctx.createRadialGradient(
                x + drift, y, 0,
                x + drift, y, radius
            );

            const colors = [
                [
                    'rgba(255,165,226,0.10)',
                    'rgba(255,165,226,0)'
                ],
                [
                    'rgba(140,151,255,0.13)',
                    'rgba(140,151,255,0)'
                ],
                [
                    'rgba(210,185,255,0.12)',
                    'rgba(210,185,255,0)'
                ]
            ][i % 3];

            cloud.addColorStop(0, colors[0]);
            cloud.addColorStop(1, colors[1]);

            ctx.fillStyle = cloud;

            ctx.fillRect(
                -bandWidth / 2,
                -bandHeight,
                bandWidth,
                bandHeight * 2
            );
        }

        // GALAXY DUST
        for (let i = 0; i < 105; i++) {

            const x =
                ((i * 137.5 +
                    tick * (0.10 + (i % 4) * 0.025))
                    % bandWidth) - bandWidth / 2;

            const y =
                Math.sin(i * 12.989 + tick * 0.003) *
                bandHeight * 0.30;

            const alpha =
                0.12 +
                (Math.sin(tick * 0.025 + i) + 1) * 0.12;

            ctx.globalAlpha = alpha;

            ctx.fillStyle =
                i % 4 === 0 ? '#ffd9f5' : '#d8d0ff';

            ctx.beginPath();

            ctx.arc(
                x,
                y,
                i % 7 === 0 ? 1.35 : 0.65,
                0,
                Math.PI * 2
            );

            ctx.fill();
        }

        ctx.restore();
        ctx.globalAlpha = 1;
    }

    // GLOWING STAR EFFECT
    function sparkle(x, y, r, alpha, color) {

        ctx.globalAlpha = alpha;

        ctx.fillStyle = 'rgb(' + color + ')';

        ctx.shadowColor = 'rgb(' + color + ')';

        ctx.shadowBlur = r * 6;

        ctx.beginPath();

        ctx.arc(
            x,
            y,
            Math.max(0.2, r),
            0,
            Math.PI * 2
        );

        ctx.fill();

        ctx.shadowBlur = 0;

        ctx.strokeStyle =
            'rgba(' + color + ',' + (alpha * 0.75) + ')';

        ctx.lineWidth = 0.7;

        ctx.beginPath();

        ctx.moveTo(x - r * 3.5, y);
        ctx.lineTo(x + r * 3.5, y);

        ctx.moveTo(x, y - r * 3.5);
        ctx.lineTo(x, y + r * 3.5);

        ctx.stroke();
    }

    // CREATE ASTEROID
    function createAsteroid(x, y) {

        if (asteroids.length >= 18) {
            asteroids.shift();
        }

        const radius = 13 + Math.random() * 21;

        const points = [];

        const sides =
            9 + ((Math.random() * 5) | 0);

        for (let i = 0; i < sides; i++) {

            const angle =
                (i / sides) * Math.PI * 2;

            const distance =
                radius * (0.76 + Math.random() * 0.34);

            points.push({
                x: Math.cos(angle) * distance,
                y: Math.sin(angle) * distance
            });
        }

        asteroids.push({
            x,
            y,
            radius,
            points,

            vx: (Math.random() - 0.5) * 1.15,
            vy: 0.25 + Math.random() * 0.8,

            rotation: Math.random() * Math.PI * 2,

            spin: (Math.random() - 0.5) * 0.035,

            life: 1,

            shade: 105 + Math.floor(Math.random() * 55),

            craters: Array.from(
                { length: 3 },
                () => ({
                    x: (Math.random() - 0.5) * radius,
                    y: (Math.random() - 0.5) * radius,
                    r: radius * (0.09 + Math.random() * 0.13)
                })
            )
        });
    }

    // DRAW AND ANIMATE ASTEROIDS
    function drawAsteroids() {

        asteroids = asteroids.filter(a =>
            a.life > 0 &&
            a.y < H + 100 &&
            a.x > -100 &&
            a.x < W + 100
        );

        asteroids.forEach(a => {

            a.x += a.vx;
            a.y += a.vy;

            a.rotation += a.spin;

            a.life -= 0.0009;

            ctx.save();

            ctx.translate(a.x, a.y);

            ctx.rotate(a.rotation);

            ctx.globalAlpha = Math.min(1, a.life * 2);

            ctx.shadowColor = 'rgba(190,160,255,.75)';
            ctx.shadowBlur = 19;

            ctx.beginPath();

            a.points.forEach((p, i) => {

                if (i) {
                    ctx.lineTo(p.x, p.y);
                } else {
                    ctx.moveTo(p.x, p.y);
                }

            });

            ctx.closePath();

            const rock = ctx.createLinearGradient(
                -a.radius,
                -a.radius,
                a.radius,
                a.radius
            );

            rock.addColorStop(
                0,
                'rgb(' +
                (a.shade + 38) + ',' +
                (a.shade + 30) + ',' +
                (a.shade + 48) + ')'
            );

            rock.addColorStop(
                0.55,
                'rgb(' +
                a.shade + ',' +
                (a.shade - 8) + ',' +
                (a.shade + 8) + ')'
            );

            rock.addColorStop(
                1,
                'rgb(' +
                (a.shade - 38) + ',' +
                (a.shade - 42) + ',' +
                (a.shade - 25) + ')'
            );

            ctx.fillStyle = rock;
            ctx.fill();

            ctx.shadowBlur = 0;

            ctx.strokeStyle = 'rgba(230,220,255,.42)';
            ctx.lineWidth = 1;
            ctx.stroke();

            // ASTEROID CRATERS
            a.craters.forEach(c => {

                ctx.fillStyle = 'rgba(35,29,52,.30)';

                ctx.beginPath();

                ctx.arc(
                    c.x,
                    c.y,
                    c.r,
                    0,
                    Math.PI * 2
                );

                ctx.fill();

                ctx.strokeStyle =
                    'rgba(225,215,245,.13)';

                ctx.stroke();
            });

            ctx.restore();
        });

        ctx.globalAlpha = 1;
    }

    // MAIN ANIMATION
    function drawFrame() {

        tick++;

        ctx.clearRect(0, 0, W, H);

        drawMilkyWay();

        const scroll = window.scrollY || 0;

        // TWINKLING STARS
        stars.forEach(s => {

            s.p += s.s;

            const alpha =
                0.3 + 0.7 * Math.abs(Math.sin(s.p));

            const y =
                ((s.y - scroll * s.depth * 0.18) % H + H) % H;

            if (s.big) {

                sparkle(
                    s.x,
                    y,
                    s.r,
                    alpha,
                    s.c
                );

            } else {

                ctx.globalAlpha = alpha;

                ctx.fillStyle = 'rgb(' + s.c + ')';

                ctx.beginPath();

                ctx.arc(
                    s.x,
                    y,
                    s.r,
                    0,
                    Math.PI * 2
                );

                ctx.fill();
            }
        });

        // RANDOM SHOOTING STARS
        if (Math.random() < 0.004 && shooters.length < 2) {

            shooters.push({
                x: Math.random() * W * 0.8 + W * 0.2,
                y: Math.random() * H * 0.4,
                age: 0
            });
        }

        shooters = shooters.filter(m => {

            m.x -= 10;
            m.y += 4.5;
            m.age++;

            const gradient = ctx.createLinearGradient(
                m.x,
                m.y,
                m.x + 115,
                m.y - 50
            );

            gradient.addColorStop(
                0,
                'rgba(255,255,255,1)'
            );

            gradient.addColorStop(
                1,
                'rgba(160,125,255,0)'
            );

            ctx.globalAlpha =
                Math.max(0, 1 - m.age / 65);

            ctx.strokeStyle = gradient;
            ctx.lineWidth = 2;

            ctx.beginPath();

            ctx.moveTo(m.x, m.y);
            ctx.lineTo(m.x + 115, m.y - 50);

            ctx.stroke();

            return m.age < 65;
        });

        // CURSOR PARTICLES
        trail = trail.filter(t => {

            t.x += t.vx;
            t.y += t.vy;

            t.vy += 0.025;
            t.life -= 0.025;

            if (t.life <= 0) return false;

            sparkle(
                t.x,
                t.y,
                t.r * t.life,
                t.life,
                t.c
            );

            return true;
        });

        drawAsteroids();

        ctx.globalAlpha = 1;

        requestAnimationFrame(drawFrame);
    }

    // CREATE MOUSE TRAIL
    function addTrail(x, y) {

        for (let i = 0; i < 2; i++) {

            trail.push({
                x,
                y,

                vx: (Math.random() - 0.5) * 1.4,

                vy: (Math.random() - 0.5) * 1.4 - 0.35,

                r: Math.random() * 1.5 + 0.7,

                life: 1,

                c: COLORS[
                    (Math.random() * COLORS.length) | 0
                ]
            });
        }

        if (trail.length > 150) {
            trail.splice(0, trail.length - 150);
        }
    }

    // MOUSE MOVEMENT
    let lastMove = 0;

    window.addEventListener('pointermove', e => {

        const now = Date.now();

        if (now - lastMove < 28 || reduceMotion) {
            return;
        }

        lastMove = now;

        addTrail(e.clientX, e.clientY);

    }, { passive: true });

    // CLICK BACKGROUND TO CREATE ASTEROIDS
    window.addEventListener('click', e => {

        if (e.target.closest(
            'a, button, input, textarea, select, label, form, ' +
            '.project-card, .skill-card, .modern-project-card, ' +
            '.auth-container, .profile-card, .edit-profile-card'
        )) {
            return;
        }

        createAsteroid(e.clientX, e.clientY);

    });

    // WINDOW RESIZE
    window.addEventListener('resize', resize, {
        passive: true
    });

    resize();

    requestAnimationFrame(drawFrame);

})();
