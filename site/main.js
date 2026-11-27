// GitHub'a yükleyince burayı "kullanıcı-adı/repo-adı" olarak değiştirin.
const REPO = 'KULLANICI/pervane';

const reduceMotion = matchMedia('(prefers-reduced-motion: reduce)').matches;

// İndirme ve kaynak kodu bağlantıları
document.querySelectorAll('[data-download]').forEach((a) => {
  if (a.closest('.nav') || a.closest('.hero')) {
    a.href = '#indir';
  } else {
    a.href = `https://github.com/${REPO}/releases/latest`;
  }
});
document.querySelectorAll('[data-repo-link]').forEach((a) => {
  a.href = `https://github.com/${REPO}`;
});

// Lenis ile yumuşak kaydırma (hareket azaltma tercihi açıksa kapalı)
let lenis = null;
if (!reduceMotion && window.Lenis) {
  lenis = new Lenis({ duration: 1.15, easing: (t) => 1 - Math.pow(1 - t, 3), smoothWheel: true });
  const raf = (time) => { lenis.raf(time); requestAnimationFrame(raf); };
  requestAnimationFrame(raf);
}

// Sayfa içi bağlantılar Lenis üzerinden kaysın; sabit menü yüksekliği kadar pay bırak
document.querySelectorAll('a[href^="#"]').forEach((a) => {
  a.addEventListener('click', (e) => {
    const id = a.getAttribute('href');
    const target = id.length > 1 && document.querySelector(id);
    if (!target) return;
    e.preventDefault();
    if (lenis) lenis.scrollTo(target, { offset: -72 });
    else target.scrollIntoView({ behavior: reduceMotion ? 'auto' : 'smooth' });
  });
});

// Kaydırınca beliren öğeler
const io = new IntersectionObserver((entries) => {
  entries.forEach((entry) => {
    if (entry.isIntersecting) {
      entry.target.classList.add('in');
      io.unobserve(entry.target);
    }
  });
}, { threshold: 0.12, rootMargin: '0px 0px -40px 0px' });
document.querySelectorAll('.reveal').forEach((el) => io.observe(el));

// Fan kanatları kaydırma hızıyla biraz hızlansın
const blades = document.querySelector('.blades');
if (lenis && blades) {
  lenis.on('scroll', ({ velocity }) => {
    const rate = 1 + Math.min(4, Math.abs(velocity) / 8);
    blades.getAnimations().forEach((anim) => { anim.playbackRate = rate; });
  });
}

// Arka plan müziği: muzik/circe.mp3 varsa düğme görünür; kısık sesle, yalnızca tıklayınca çalar.
const audio = document.getElementById('bgm');
const music = document.querySelector('.music');
const VOLUME = 0.12;

fetch(audio.getAttribute('src'), { method: 'HEAD' })
  .then((res) => { if (res.ok) music.hidden = false; })
  .catch(() => {});

music.addEventListener('click', async () => {
  if (audio.paused) {
    audio.volume = 0;
    try { await audio.play(); } catch { return; }
    music.setAttribute('aria-pressed', 'true');
    fade(VOLUME);
  } else {
    music.setAttribute('aria-pressed', 'false');
    fade(0, () => audio.pause());
  }
});

function fade(to, done) {
  const from = audio.volume;
  const start = performance.now();
  const step = (now) => {
    const t = Math.min(1, (now - start) / 800);
    audio.volume = from + (to - from) * t;
    if (t < 1) requestAnimationFrame(step);
    else if (done) done();
  };
  requestAnimationFrame(step);
}
