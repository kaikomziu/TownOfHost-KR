// 星空と、画面に入った部分をふわっと出す演出
document.documentElement.classList.add('js');
addEventListener('DOMContentLoaded', () => {
  const io = new IntersectionObserver(list => list.forEach(e => { if (e.isIntersecting) { e.target.classList.add('in'); io.unobserve(e.target); } }), { threshold: .08 });
  document.querySelectorAll('.reveal').forEach(e => io.observe(e));
  const cv = document.getElementById('stars');
  if (!cv) return;
  const ctx = cv.getContext('2d'), still = matchMedia('(prefers-reduced-motion: reduce)').matches;
  let stars = [];
  const size = () => {
    cv.width = innerWidth; cv.height = innerHeight;
    stars = Array.from({ length: Math.round(innerWidth * innerHeight / 7000) }, () => ({ x: Math.random() * cv.width, y: Math.random() * cv.height, r: Math.random() * 1.3 + .2, p: Math.random() * 6.28, s: Math.random() * .18 + .03 }));
  };
  const draw = t => {
    ctx.clearRect(0, 0, cv.width, cv.height);
    ctx.fillStyle = '#fff';
    for (const s of stars) {
      ctx.globalAlpha = .2 + .6 * Math.abs(Math.sin(s.p + t / 1500));
      ctx.beginPath(); ctx.arc(s.x, s.y, s.r, 0, 6.28); ctx.fill();
      if (!still && (s.y += s.s) > cv.height) s.y = 0;
    }
    if (!still) requestAnimationFrame(draw);
  };
  addEventListener('resize', size); size(); requestAnimationFrame(draw);
});
