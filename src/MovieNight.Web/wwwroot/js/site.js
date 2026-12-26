// fallback: если постер не загрузился — прячем <img>, остаётся градиент-заглушка
document.addEventListener('error', e => {
    if (e.target.matches('img.card-poster')) e.target.style.display = 'none';
}, true);

document.addEventListener('DOMContentLoaded', () => {
    // Plyr — один раз на все .player, и только если библиотека успела загрузиться
    if (window.Plyr) {
        document.querySelectorAll('.player').forEach(el => new Plyr(el, {
            tooltips: { controls: true, seek: true },
            settings: ['speed', 'loop']
        }));
    }
});

document.getElementById('fileInput')?.addEventListener('change', e => {
    document.getElementById('fileName').textContent =
        e.target.files[0]?.name ?? 'файл не выбран';
});

// ---------- Эмбеды: Rutube / VK / YouTube играют только в iframe ----------
const EMBED_RE = /https:\/\/(rutube\.ru|vkvideo\.ru|([\w-]+\.)*youtube\.com)\//;

// Rutube: /video/<id>/ → /play/embed/<id>/  (в iframe играет только embed-формат)
function toEmbed(src) {
    const m = src.match(/rutube\.ru\/(?:video|shorts|play\/embed)\/([a-f0-9]+)/i);
    return m ? 'https://rutube.ru/play/embed/' + m[1] + '/' : src;
}

// ---------- Плейлист (Музыка / Клипы) ----------
function playRow(row) {
    const src = row.dataset.src;
    if (!src) return;

    const media = document.getElementById('playlistPlayer');   // <video> или <audio>
    const embedBox = document.getElementById('playlistEmbed'); // iframe для эмбедов

    if (EMBED_RE.test(src)) {
        // Клипы без прямого файла: гасим медиа, показываем iframe
        if (media) { media.pause(); media.removeAttribute('src'); media.load(); }
        if (embedBox) {
            embedBox.innerHTML =
                '<iframe src="' + toEmbed(src) + '" allow="autoplay; fullscreen; encrypted-media; picture-in-picture" allowfullscreen frameborder="0"></iframe>';
            embedBox.hidden = false;
        }
    } else {
        if (embedBox) { embedBox.hidden = true; embedBox.innerHTML = ''; }
        if (media) {
            if (media.dataset.src !== src) { media.dataset.src = src; media.src = src; }
            media.play().catch(() => { });   // автозапуск могут запретить — не роняем страницу
        }
    }

    document.querySelectorAll('.playlist-item.playing').forEach(x => x.classList.remove('playing'));
    row.classList.add('playing');

    const now = document.getElementById('playlistNow');
    if (now) now.textContent = row.dataset.title;
}

// клик по строке плейлиста — играем (клик по ссылке «Открыть» не перехватываем)
document.addEventListener('click', e => {
    const row = e.target.closest('.playlist-item');
    if (!row || !row.dataset.src) return;
    if (e.target.closest('a')) return;
    playRow(row);
});

// кончился трек — автоматически берём следующий с файлом
// (для эмбедов событие ended не всплывает — там автоперехода не будет)
document.getElementById('playlistPlayer')?.addEventListener('ended', () => {
    let next = document.querySelector('.playlist-item.playing')?.nextElementSibling;
    while (next && !next.dataset.src) next = next.nextElementSibling;
    if (next) playRow(next);
});

// ---------- Мини-видео: просмотр с карточек ----------
const miniVideoBox = document.getElementById('miniVideoBox');
const miniVideo = document.getElementById('miniVideo');
const miniVTitle = document.getElementById('miniVTitle');
const miniVToggle = document.getElementById('miniVToggle');
const miniVClose = document.getElementById('miniVClose');

function miniVideoPlay(src, title) {
    if (!miniVideoBox) return;
    // аудио и видео не играют одновременно
    if (typeof miniAudio !== 'undefined' && miniAudio && !miniAudio.paused) {
        miniAudio.pause();
        if (typeof miniToggle !== 'undefined' && miniToggle) miniToggle.textContent = '▶';
    }
    if (miniVideo.getAttribute('src') !== src) {
        miniVideo.src = src;
        miniVTitle.textContent = title || '';
    }
    miniVideoBox.hidden = false;
    miniVideo.play().catch(() => { });
    if (miniVToggle) miniVToggle.textContent = '⏸';
}

if (miniVideoBox) {
    miniVToggle.addEventListener('click', () => {
        if (miniVideo.paused) { miniVideo.play().catch(() => { }); miniVToggle.textContent = '⏸'; }
        else { miniVideo.pause(); miniVToggle.textContent = '▶'; }
    });

    miniVClose.addEventListener('click', () => {
        miniVideo.pause();
        miniVideo.removeAttribute('src');
        miniVideoBox.hidden = true;
        miniVToggle.textContent = '▶';
    });

    // клик по ▶ на карточке: аудио — в пилюлю, видео — в окошко
    document.addEventListener('click', e => {
        const play = e.target.closest('.hover-play');
        if (!play) return;
        // эмбеды (Rutube и др.) с карточки не играем — пусть ведут на страницу деталей
        if (EMBED_RE.test(play.dataset.src ?? '')) return;
        e.preventDefault();
        if (play.dataset.type === 'audio') miniPlay(play.dataset.src, play.dataset.title);
        else miniVideoPlay(play.dataset.src, play.dataset.title);
    });
}

// ---------- Автозапуск трека из карточки (?play=<id>) ----------
const params = new URLSearchParams(location.search);
const playId = params.get('play');
if (playId) {
    const row = document.querySelector(`.playlist-item[data-id="${playId}"]`);
    if (row) {
        row.scrollIntoView({ block: 'center', behavior: 'smooth' });
        playRow(row);
        // если браузер запретил автозапуск без жеста — дозафиксируем на первом касании
        const resume = () => {
            document.removeEventListener('pointerdown', resume);
            const embed = document.getElementById('playlistEmbed');
            const media = document.getElementById('playlistPlayer');
            const playing = (embed && !embed.hidden) || (media && !media.paused);
            if (!playing) playRow(row);
        };
        document.addEventListener('pointerdown', resume);
    }
}

// клик по ⬇ на карточке: скачиваем файл, не давая клику всплыть до ссылки-карточки
document.addEventListener('click', e => {
    const dl = e.target.closest('.hover-dl, .js-download');
    if (!dl) return;
    const url = dl.dataset.url ?? dl.getAttribute('href');
    if (!url) return;
    e.preventDefault();
    e.stopPropagation();
    downloadFile(url, dl.dataset.title);
});

// Универсальное скачивание: пытаемся забрать файл в blob (тогда работает и для
// внешних ссылок, если сервер отдаёт CORS), иначе открываем в новой вкладке

// Универсальное скачивание: забираем файл в blob (работает при открытом CORS),
// иначе — anchor с download (тот же origin), иначе — новая вкладка
async function downloadFile(url, title) {
    // чистое имя: срезаем query-строку (?utm_...) и хвост якоря
    const base = url.split(/[?#]/)[0];
    const ext = (base.match(/\.[a-z0-9]{2,5}$/i) || [''])[0];

    // имя из title, но без мусора в конце; если расширения нет — дописываем из URL
    let name = (title || '').replace(/[\\/:*?"<>|]/g, '').trim();
    if (name) {
        if (ext && !name.toLowerCase().endsWith(ext.toLowerCase())) name += ext;
    } else {
        name = base.split('/').pop() || 'file';
    }

    try {
        const r = await fetch(url);
        if (!r.ok) throw new Error(r.status);
        const blob = await r.blob();
        const a = document.createElement('a');
        a.href = URL.createObjectURL(blob);
        a.download = name;
        document.body.appendChild(a);
        a.click();
        a.remove();
        setTimeout(() => URL.revokeObjectURL(a.href), 5000);
        return;
    } catch { /* CORS или сеть — пробуем запасные пути */ }

    const a = document.createElement('a');
    a.href = url;
    a.download = name;           // сработает для наших же файлов с /Download/
    a.target = '_blank';         // на случай кросс-домена: хотя бы откроем
    a.rel = 'noopener';
    document.body.appendChild(a);
    a.click();
    a.remove();
}

document.querySelectorAll('[data-confirm]').forEach(btn => {
    btn.addEventListener('click', e => {
        if (!confirm(btn.dataset.confirm)) e.preventDefault();
    });
});



