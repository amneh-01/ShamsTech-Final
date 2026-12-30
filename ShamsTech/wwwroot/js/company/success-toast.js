(function () {
    'use strict';
    function init() {
        document.querySelectorAll('.ec-notice:not(.ec-notice-error)').forEach(function (source) {
            if (!source.textContent.trim() || source.dataset.successToastReady) return;
            source.dataset.successToastReady = 'true';
            source.classList.add('ec-success-toast');
            const close = document.createElement('button');
            close.type = 'button';
            close.className = 'ec-success-toast-close';
            close.setAttribute('aria-label', 'Dismiss success message');
            close.textContent = '×';
            source.appendChild(close);
            const remove = function () {
                source.classList.add('ec-success-toast-hidden');
                window.setTimeout(function () { source.remove(); }, 220);
            };
            const timer = window.setTimeout(remove, 3000);
            close.addEventListener('click', function () {
                window.clearTimeout(timer);
                remove();
            });
        });
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
}());
