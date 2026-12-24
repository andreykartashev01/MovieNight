// fallback: если постер не загрузился — прячем <img>, остаётся градиент-заглушка
document.addEventListener('error', e => {
    if (e.target.matches('img.card-poster')) e.target.style.display = 'none';
}, true);

document.getElementById('fileInput')?.addEventListener('change', e => {
    document.getElementById('fileName').textContent =
        e.target.files[0]?.name ?? 'файл не выбран';
});
document.addEventListener('DOMContentLoaded', () => {
    if (window.Plyr) document.querySelectorAll('.player').forEach(el => new Plyr(el));
});
document.querySelectorAll('.player').forEach(el => new Plyr(el, {
    tooltips: { controls: true, seek: true },
    settings: ['speed', 'loop']
}));

