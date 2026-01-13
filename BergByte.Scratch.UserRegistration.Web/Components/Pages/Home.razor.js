let matrixInterval = null;
let matrixResizeListener = null;

export function startMatrixAnimation() {
    const canvas = document.getElementById('matrixCanvas');
    if (!canvas) return;

    const ctx = canvas.getContext('2d');

    // Clear previous interval to prevent speed up
    if (matrixInterval) {
        clearInterval(matrixInterval);
        matrixInterval = null;
    }

    // Making the canvas full screen
    canvas.height = window.innerHeight;
    canvas.width = window.innerWidth;

    // Clear canvas for restart effect
    ctx.fillStyle = "black";
    ctx.fillRect(0, 0, canvas.width, canvas.height);

    // Matrix characters
    const matrix = "ABCDEFGHIJKLMNOPQRSTUVWXYZ123456789@#$%^&*()*&^%";
    const chars = matrix.split("");
    const fontSize = 14;
    const columns = canvas.width / fontSize;
    const drops = Array.from({ length: columns }, () => 1);

    function draw() {
        ctx.fillStyle = "rgba(0, 0, 0, 0.04)";
        ctx.fillRect(0, 0, canvas.width, canvas.height);

        ctx.fillStyle = "#0F0";
        ctx.font = `${fontSize}px arial`;

        for (let i = 0; i < drops.length; i++) {
            const text = chars[Math.floor(Math.random() * chars.length)];
            ctx.fillText(text, i * fontSize, drops[i] * fontSize);

            if (drops[i] * fontSize > canvas.height && Math.random() > 0.975) {
                drops[i] = 0;
            }

            drops[i]++;
        }
    }

    matrixInterval = setInterval(draw, 35);

    // Handle resize (ensure only one listener)
    if (!matrixResizeListener) {
        matrixResizeListener = () => {
            canvas.height = window.innerHeight;
            canvas.width = window.innerWidth;
        };
        window.addEventListener('resize', matrixResizeListener);
    }
}

export function isCoarsePointer() {
    return window.matchMedia('(pointer: coarse)').matches;
}

export function watchCoarsePointer(dotnetHelper) {
    const mediaQuery = window.matchMedia('(pointer: coarse)');
    mediaQuery.addEventListener('change', e => {
        dotnetHelper.invokeMethodAsync('UpdateCoarsePointer', e.matches);
    });
}
