// GitHub'a yükleyince burayı "kullanıcı-adı/repo-adı" olarak değiştirin.
const REPO = 'KULLANICI/fanatic';

window.__fanReady = true;
const reduceMotion = matchMedia('(prefers-reduced-motion: reduce)').matches;
const fine = matchMedia('(hover: hover) and (pointer: fine)').matches;
const clamp = (v, a, b) => Math.min(b, Math.max(a, v));
const $ = (s, r = document) => r.querySelector(s);
const $$ = (s, r = document) => [...r.querySelectorAll(s)];

const LANG = document.documentElement.lang === 'tr' ? 'tr' : 'en';
const STR = {
  en: { src: 'Source', notSet: 'The download link is not set up yet.', started: 'The download has started. If it did not, use the link below.' },
  tr: { src: 'Kaynak', notSet: 'İndirme bağlantısı henüz ayarlanmadı.', started: 'İndirme başladı. Başlamadıysa aşağıdaki bağlantıyı kullan.' },
}[LANG];
// Sitenin kökü (main.js her zaman kökte durur): yorumlar.json buradan çözülür
const mainScript = $('script[src$="main.js"]');
const ROOT = mainScript ? new URL('.', mainScript.src) : new URL('./', location.href);

// Tema anahtarı: seçimi localStorage'a yazar (başarısız olursa yalnızca bu oturumda geçerli)
const themeBtns = $$('[data-theme-set]');
const syncThemeBtns = () => themeBtns.forEach((b) => b.setAttribute('aria-pressed', String(b.dataset.themeSet === document.documentElement.dataset.theme)));
themeBtns.forEach((b) => b.addEventListener('click', () => {
  if (window.__setTheme) window.__setTheme(b.dataset.themeSet, true);
  else document.documentElement.dataset.theme = b.dataset.themeSet;
  syncThemeBtns();
}));
syncThemeBtns();

// İndirme bağlantıları HTML'de thanks sayfasına gider; kaynak kodu bağlantıları buradan
$$('[data-repo-link]').forEach((a) => { a.href = `https://github.com/${REPO}`; });

// Lenis ile yumuşak kaydırma (hareket azaltma tercihi açıksa kapalı)
let lenis = null;
if (!reduceMotion && window.Lenis) {
  lenis = new Lenis({ duration: 1.15, easing: (t) => 1 - Math.pow(1 - t, 3), smoothWheel: true });
}

// Sayfa içi bağlantılar
$$('a[href^="#"]').forEach((a) => {
  a.addEventListener('click', (e) => {
    const id = a.getAttribute('href');
    const target = id.length > 1 && $(id);
    if (!target) return;
    e.preventDefault();
    if (lenis) lenis.scrollTo(target, { offset: id === '#live' ? 0 : -106 });
    else target.scrollIntoView({ behavior: reduceMotion ? 'auto' : 'smooth' });
  });
});

// Kaydırınca beliren öğeler
const io = new IntersectionObserver((entries) => {
  entries.forEach((en) => {
    if (!en.isIntersecting) return;
    en.target.classList.add('in');
    if (en.target.dataset.count !== undefined) countUp(en.target);
    io.unobserve(en.target);
  });
}, { threshold: 0.15, rootMargin: '0px 0px -40px 0px' });
$$('.reveal, .mh, .honest-in, [data-count]').forEach((el) => io.observe(el));

function countUp(el) {
  const to = +el.dataset.count;
  if (reduceMotion || !to) { el.textContent = to; return; }
  const t0 = performance.now();
  const step = (now) => {
    const t = clamp((now - t0) / 1400, 0, 1);
    el.textContent = Math.round(to * (1 - Math.pow(1 - t, 4)));
    if (t < 1) requestAnimationFrame(step);
  };
  requestAnimationFrame(step);
}

// Yalnızca ana sayfada: hero, sabitlenmiş sahne, canlı veri
const hero = $('#hero');
if (hero) initHome();
function initHome() {
  // Hero açılışı
  setTimeout(() => hero.classList.add('go'), 60);

  // Canlı hissi veren örnek veri (hero)
  const hRpm = $('#hRpm'), hCpu = $('#hCpu'), hGpu = $('#hGpu'), hPeak = $('#hPeak'), hSpark = $('#hSpark');
  const fmt = (n) => String(n).replace(/\B(?=(\d{3})+(?!\d))/g, ' ');
  let series = Array.from({ length: 40 }, (_, i) => 3300 + Math.sin(i / 4) * 300 + Math.random() * 120);
  let peak = 4120;
  function tick() {
    const last = series[series.length - 1];
    const next = clamp(last + (Math.random() - 0.46) * 260, 2600, 4400);
    series.push(next); series.shift();
    peak = Math.max(peak, Math.round(next));
    hRpm.textContent = Math.round(next);
    hCpu.textContent = Math.round(66 + (next - 2600) / 160) + '°C';
    hGpu.textContent = Math.round(58 + (next - 2600) / 200) + '°C';
    hPeak.textContent = fmt(peak) + ' RPM';
    hSpark.setAttribute('points', series.map((v, i) => `${(i / 39 * 240).toFixed(1)},${(46 - (v - 2400) / 2100 * 44).toFixed(1)}`).join(' '));
  }
  tick();
  if (!reduceMotion) setInterval(tick, 900);

  // Fan, imleç, sabitlenmiş sahne: tek rAF döngüsü
  const fanA = $('.fan-a'), fanB = $('.fan-b');
  const letters = $$('.wm .l');
  const glow = $('.glow');
  const stage = $('#live');
  const rpmNum = $('#rpmNum');
  const gPath = $('#gPath');
  const s1 = $('.s1'), s2 = $('.s2');
  const modeEls = $$('.modes [data-m]');
  const RPMS = [2100, 3200, 3800];

  let angle = 0, vel = 0, scrollV = 0;
  let mx = innerWidth / 2, my = innerHeight / 2, gx = mx, gy = my;
  let rpmShown = RPMS[0], rpmTarget = RPMS[0], lastRpm = '';
  let curMode = -1, curPhase = -1;

  if (fine && !reduceMotion) {
    addEventListener('pointermove', (e) => { mx = e.clientX; my = e.clientY; }, { passive: true });
    // Mıknatıslı düğmeler
    $$('.mag').forEach((b) => {
      b.addEventListener('pointermove', (e) => {
        const r = b.getBoundingClientRect();
        b.style.transform = `translate(${(e.clientX - r.left - r.width / 2) * 0.22}px, ${(e.clientY - r.top - r.height / 2) * 0.35}px)`;
      });
      b.addEventListener('pointerleave', () => { b.style.transform = ''; });
    });
  }

  function updateStage() {
    const r = stage.getBoundingClientRect();
    const total = r.height - innerHeight;
    if (total <= 0) return;
    const p = clamp(-r.top / total, 0, 1);
    const mode = p < 0.2 ? 0 : p < 0.42 ? 1 : 2;
    const phase = p < 0.62 ? 0 : 1;
    rpmTarget = RPMS[mode] + (p > 0.42 && p < 0.62 ? Math.round((p - 0.42) * 120) : 0);
    if (mode !== curMode) { curMode = mode; modeEls.forEach((m, i) => m.classList.toggle('on', i === mode)); }
    if (phase !== curPhase) { curPhase = phase; stage.dataset.phase = phase; }
    gPath.style.strokeDashoffset = 1 - clamp(p / 0.58, 0, 1);
    const q = clamp((p - 0.55) / 0.15, 0, 1);
    s1.style.transform = `translate3d(0,${-q * 40}px,0) scale(${1 - q * 0.06})`;
    s1.style.opacity = 1 - q * 0.85;
    s2.style.opacity = q;
    s2.style.transform = `translate3d(0,${(1 - q) * 60}px,0)`;
  }

  function loop(time) {
    if (lenis) lenis.raf(time);
    // fan: kaydırma hızıyla hızlanır
    scrollV += ((lenis ? Math.abs(lenis.velocity) : 0) - scrollV) * 0.08;
    vel = 0.06 + Math.min(2.4, scrollV * 0.05);
    angle += vel;
    fanA.style.transform = `rotate(${angle}deg)`;
    fanB.style.transform = `rotate(${-angle * 0.6}deg)`;
    if (fine) {
      gx += (mx - gx) * 0.12; gy += (my - gy) * 0.12;
      glow.style.transform = `translate3d(${gx - 320}px,${gy - 320}px,0)`;
      // harfler imleçten hafifçe kaçar
      const hr = hero.getBoundingClientRect();
      if (hr.bottom > 0) {
        letters.forEach((l) => {
          const b = l.getBoundingClientRect();
          const d = (mx - (b.left + b.width / 2)) / innerWidth;
          l.style.transform = `translate3d(0,${Math.abs(my - (b.top + b.height / 2)) < 260 ? -Math.max(0, 0.16 - Math.abs(d)) * 40 : 0}px,0)`;
        });
      }
    }
    if (document.documentElement.classList.contains('js')) {
      updateStage();
      rpmShown += (rpmTarget - rpmShown) * 0.1;
      const s = String(Math.round(rpmShown));
      if (s !== lastRpm) { rpmNum.textContent = s; lastRpm = s; }
    }
    requestAnimationFrame(loop);
  }
  if (!reduceMotion) requestAnimationFrame(loop);

}

// Arka plan müziği: muzik/circe.mp3 varsa düğme görünür; kısık sesle, yalnızca tıklayınca çalar.
const audio = document.getElementById('bgm');
const music = $('.music');
const VOLUME = 0.12;

if (audio && music) fetch(audio.getAttribute('src'), { method: 'HEAD' })
  .then((res) => { if (res.ok) music.hidden = false; })
  .catch(() => {});

let isPlaying = false, ctx = null, gain = null, fadeId = 0;

if (music) music.addEventListener('click', async () => {
  if (!ctx) {
    // iOS audio.volume'u yok sayar: sesi Web Audio kazanç düğümünden geçir
    const AC = window.AudioContext || window.webkitAudioContext;
    if (AC) {
      ctx = new AC();
      gain = ctx.createGain();
      gain.gain.value = 0;
      ctx.createMediaElementSource(audio).connect(gain).connect(ctx.destination);
    } else {
      audio.volume = 0;
    }
  }
  if (ctx && ctx.state === 'suspended') { try { await ctx.resume(); } catch {} }
  isPlaying = !isPlaying;
  music.setAttribute('aria-pressed', String(isPlaying));
  if (isPlaying) {
    try { await audio.play(); } catch { isPlaying = false; music.setAttribute('aria-pressed', 'false'); return; }
    if (!isPlaying) return;
    fade(VOLUME);
  } else {
    fade(0, () => { if (!isPlaying) audio.pause(); });
  }
});

function level() { return gain ? gain.gain.value : audio.volume; }
function setLevel(v) { if (gain) gain.gain.value = v; else audio.volume = v; }

function fade(to, done) {
  const id = ++fadeId; // yeni geçiş eskisini iptal eder
  const from = level();
  const start = performance.now();
  const step = (now) => {
    if (id !== fadeId) return;
    const t = Math.min(1, (now - start) / 800);
    setLevel(from + (to - from) * t);
    if (t < 1) requestAnimationFrame(step);
    else if (done) done();
  };
  requestAnimationFrame(step);
}

// Yorumlar: yorumlar.json doluysa kartları çizer, boşsa HTML'deki boş durum kalır
const yBox = $('#reviews-box');
if (yBox) {
  fetch(new URL('yorumlar.json', ROOT), { cache: 'no-cache' })
    .then((r) => (r.ok ? r.json() : []))
    .then((list) => {
      if (!Array.isArray(list)) return;
      const items = list.filter((y) => y && typeof y.yorum === 'string' && y.yorum.trim() && typeof y.ad === 'string' && y.ad.trim());
      if (!items.length) return;
      const grid = document.createElement('div');
      grid.className = 'yorum-grid';
      items.forEach((y) => {
        const card = document.createElement('figure');
        card.className = 'yorum';
        const q = document.createElement('blockquote');
        q.textContent = y.yorum;
        const by = document.createElement('p');
        by.className = 'yorum-by';
        by.textContent = [y.ad, y.model, y.tarih].filter(Boolean).join(' · ');
        card.append(q, by);
        if (typeof y.kaynak === 'string' && /^https:\/\//.test(y.kaynak)) {
          const a = document.createElement('a');
          a.href = y.kaynak; a.textContent = STR.src; a.rel = 'noopener noreferrer'; a.target = '_blank';
          a.className = 'yorum-by';
          card.append(a);
        }
        grid.append(card);
      });
      yBox.replaceChildren(grid);
    })
    .catch(() => {});
}

// Teşekkür sayfası: indirmeyi kısa bir gecikmeyle başlatır
const thanks = $('#thanks');
if (thanks && REPO.includes('KULLANICI')) {
  // Güvenlik: gerçek GitHub adı girilmeden hiçbir yerden exe indirilmesin (başkası o adı alabilir).
  const st = $('#dlState');
  if (st) st.textContent = STR.notSet;
  $$('[data-exe]').forEach((a) => { a.removeAttribute('href'); a.setAttribute('aria-disabled', 'true'); });
} else if (thanks) {
  const url = `https://github.com/${REPO}/releases/latest/download/Fanatic.exe`;
  $$('[data-exe]').forEach((a) => { a.href = url; });
  setTimeout(() => {
    const st = $('#dlState');
    if (st) st.textContent = STR.started;
    window.location.href = url;
  }, 1500);
}
