(function () {
    'use strict';
    const widget = document.getElementById('shams-site-assistant');
    if (!widget) return;
    const welcomeBubble = widget.querySelector('.sa-nudge');
    if (welcomeBubble && document.querySelector('.request-solar-page')) {
        welcomeBubble.textContent = 'Do you need help filling out your request? ☀️';
        widget.classList.add('sa-show-welcome');
        window.setTimeout(() => {
            welcomeBubble.remove();
            widget.classList.remove('sa-show-welcome');
        }, 5000);
    } else if (welcomeBubble) welcomeBubble.remove();
    const launch = widget.querySelector('.sa-launch');
    const panel = widget.querySelector('.sa-panel');
    const close = widget.querySelector('.sa-close');
    const form = widget.querySelector('.sa-form');
    const input = widget.querySelector('#sa-input');
    const send = widget.querySelector('.sa-send');
    const messages = widget.querySelector('.sa-messages');
    widget.classList.add('sa-intro');
    window.setTimeout(() => widget.classList.remove('sa-intro'), 8000);
    let busy = false;
    let previousQuestion = "";
    function scroll() { messages.scrollTop = messages.scrollHeight; }
    function bubble(text, kind, link, label) {
        const item = document.createElement('div');
        item.className = 'sa-bubble sa-bubble--' + kind;
        item.dir = 'auto';
        if (kind === 'bot') {
            const parts = String(text).split(/\n+|(?<=[.!؟])\s+/u).map(x => x.trim()).filter(Boolean);
            parts.forEach(function (part) {
                const paragraph = document.createElement('p');
                paragraph.className = 'sa-paragraph';
                paragraph.textContent = part;
                item.appendChild(paragraph);
            });
        } else item.textContent = text;
        if (link && link.startsWith('/') && !link.startsWith('//')) {
            const a = document.createElement('a');
            a.className = 'sa-link';
            a.href = link;
            a.textContent = label || 'Open page';
            item.appendChild(a);
        }
        messages.appendChild(item);
        scroll();
        return item;
    }
    let welcomed = false;
    function toggle(open) {
        if (open && !welcomed) {
            const greeting = document.querySelector('.request-solar-page')
                ? 'أهلاً فيك في شمستك ☀️\nبدك أساعدك بتقديم الطلب؟'
                : 'أهلاً فيك في شمستك ☀️\nأنا هون لأساعدك، شو حاب تعرف؟';
            bubble(greeting, 'bot');
            welcomed = true;
        }
        widget.classList.remove('sa-intro');
        widget.classList.toggle('sa-open', open);
        panel.hidden = !open;
        launch.setAttribute('aria-expanded', String(open));
        if (open) { input.focus(); scroll(); } else { launch.focus(); }
    }
    async function ask(value) {
        const question = value.trim();
        if (!question || busy) return;
        busy = true;
        send.disabled = true;
        input.value = '';
        bubble(question, 'user');
        const pending = bubble('Thinking…', 'bot');
        try {
            const body = new FormData(form);
            body.set('message', question);
            body.set('previousQuestion', previousQuestion);
            previousQuestion = question;
            const response = await fetch(widget.dataset.endpoint, { method: 'POST', body });
            if (!response.ok) throw new Error('Request failed');
            const result = await response.json();
            pending.remove();
            bubble(result.answer || 'Please try again.', 'bot', result.link, result.label);
            scroll();
        } catch (_) {
            pending.remove();
            bubble('تعذر الاتصال بالمساعد الآن. Please try again.', 'bot');
        } finally {
            busy = false;
            send.disabled = false;
            if (!panel.hidden) input.focus();
        }
    }

    launch.addEventListener('click', () => toggle(panel.hidden));
    close.addEventListener('click', () => toggle(false));
    widget.addEventListener('keydown', event => { if (event.key === 'Escape' && !panel.hidden) toggle(false); });
    form.addEventListener('submit', event => { event.preventDefault(); ask(input.value); });

}());











