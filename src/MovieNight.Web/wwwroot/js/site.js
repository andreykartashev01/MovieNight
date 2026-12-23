// fallback: если постер не загрузился — прячем <img>, остаётся градиент-заглушка
document.addEventListener('error', e => {
    if (e.target.matches('img.card-poster')) e.target.style.display = 'none';
}, true);
