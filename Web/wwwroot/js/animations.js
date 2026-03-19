// ============================================================
// animations.js — Scroll Reveal, Animated Counters, Hero Particles
// PC Builder Web App
// ============================================================

// === SCROLL REVEAL ===
const revealObserver = new IntersectionObserver((entries) => {
  entries.forEach((entry, i) => {
    if (entry.isIntersecting) {
      setTimeout(() => entry.target.classList.add('visible'), i * 100);
      revealObserver.unobserve(entry.target);
    }
  });
}, { threshold: 0.15 });

document.querySelectorAll('.reveal, .reveal-left, .reveal-right').forEach(el => revealObserver.observe(el));

// === ANIMATED COUNTERS ===
function animateCounter(el) {
  const target = el.dataset.target;
  const isPlus = target.endsWith('+');
  const isK = target.includes('K');
  const isH = target.includes('ч');
  let num = parseFloat(target.replace(/[^0-9.]/g, ''));
  const duration = 1500;
  const start = performance.now();

  function update(now) {
    const progress = Math.min((now - start) / duration, 1);
    const eased = 1 - Math.pow(1 - progress, 3);
    const current = Math.floor(eased * num);
    let display = current.toString();
    if (isK) display = (current >= 1000 ? (current / 1000).toFixed(0) + 'K' : current.toString());
    else if (isH) display = current + 'ч';
    if (isPlus) display += '+';
    el.textContent = display;
    if (progress < 1) requestAnimationFrame(update);
  }

  requestAnimationFrame(update);
}

const counterObserver = new IntersectionObserver((entries) => {
  entries.forEach(entry => {
    if (entry.isIntersecting) {
      animateCounter(entry.target);
      counterObserver.unobserve(entry.target);
    }
  });
}, { threshold: 0.5 });

document.querySelectorAll('.stat-value[data-target]').forEach(el => counterObserver.observe(el));

// === HERO PARTICLES ===
(function initParticles() {
  const canvas = document.createElement('canvas');
  canvas.id = 'particles-canvas';
  canvas.style.cssText = 'position:absolute;inset:0;width:100%;height:100%;pointer-events:none;';
  const container = document.getElementById('hero-particles');
  if (!container) return;
  container.appendChild(canvas);
  const ctx = canvas.getContext('2d');
  let W, H, particles = [];

  function resize() {
    W = canvas.width = container.offsetWidth;
    H = canvas.height = container.offsetHeight;
  }
  resize();
  window.addEventListener('resize', resize);

  const ACCENT = getComputedStyle(document.documentElement).getPropertyValue('--accent').trim() || '#00f5a0';

  for (let i = 0; i < 60; i++) {
    particles.push({
      x: Math.random() * 100,
      y: Math.random() * 100,
      r: Math.random() * 1.5 + 0.5,
      dx: (Math.random() - 0.5) * 0.015,
      dy: (Math.random() - 0.5) * 0.015,
      opacity: Math.random() * 0.5 + 0.1,
    });
  }

  function draw() {
    ctx.clearRect(0, 0, W, H);
    particles.forEach(p => {
      p.x += p.dx;
      p.y += p.dy;
      if (p.x < 0) p.x = 100;
      if (p.x > 100) p.x = 0;
      if (p.y < 0) p.y = 100;
      if (p.y > 100) p.y = 0;
      ctx.beginPath();
      ctx.arc(p.x / 100 * W, p.y / 100 * H, p.r, 0, Math.PI * 2);
      ctx.fillStyle = ACCENT + Math.round(p.opacity * 255).toString(16).padStart(2, '0');
      ctx.fill();
    });

    // Draw connections between nearby particles
    particles.forEach((a, i) => {
      particles.slice(i + 1).forEach(b => {
        const dx = (a.x - b.x) / 100 * W;
        const dy = (a.y - b.y) / 100 * H;
        const dist = Math.sqrt(dx * dx + dy * dy);
        if (dist < 120) {
          ctx.beginPath();
          ctx.moveTo(a.x / 100 * W, a.y / 100 * H);
          ctx.lineTo(b.x / 100 * W, b.y / 100 * H);
          ctx.strokeStyle = ACCENT + Math.round((1 - dist / 120) * 0.15 * 255).toString(16).padStart(2, '0');
          ctx.lineWidth = 0.5;
          ctx.stroke();
        }
      });
    });

    requestAnimationFrame(draw);
  }

  draw();
})();

// === STAGGER CHILDREN ===
document.querySelectorAll('.stagger-children').forEach(parent => {
  Array.from(parent.children).forEach((child, i) => {
    child.style.animationDelay = `${i * 0.1}s`;
    child.classList.add('reveal');
    revealObserver.observe(child);
  });
});
