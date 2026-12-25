/*
 * Tracking data is not stored in browser memory.
 * ServiceTracking must be loaded and updated through authenticated MVC actions.
 * This file only supports optional disclosure panels in server-rendered markup.
 */
document.addEventListener('click', event => {
    const trigger = event.target.closest('[data-tracking-toggle]');
    if (!trigger) return;
    const panel = document.getElementById(trigger.getAttribute('aria-controls'));
    if (!panel) return;
    const expanded = trigger.getAttribute('aria-expanded') === 'true';
    trigger.setAttribute('aria-expanded', String(!expanded));
    panel.hidden = expanded;
});