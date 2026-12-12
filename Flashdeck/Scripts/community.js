/* FlashDeck - Part D (Community and forum) client-side behaviour.
   Plain JavaScript. Each feature looks for its own data-* hook, so one file
   serves Community, DeckDetails, Forum and Thread. */
(function () {
    'use strict';

    function each(selector, fn, root) {
        Array.prototype.forEach.call((root || document).querySelectorAll(selector), fn);
    }

    /* ---------- confirm dialog ----------
       OnClientClick="return cmConfirm(this, {...})". First click opens the dialog and
       stops the postback; confirming clicks the same control again, which then posts back. */
    var dialog, pending;

    function buildDialog() {
        dialog = document.createElement('dialog');
        dialog.className = 'cm-dialog';
        dialog.innerHTML =
            '<div class="cm-dialog-body"><h3></h3><p></p></div>' +
            '<div class="cm-dialog-actions">' +
            '<button type="button" class="btn-secondary" value="cancel">Cancel</button>' +
            '<button type="button" class="btn-danger" value="ok"></button></div>';
        document.body.appendChild(dialog);
        dialog.addEventListener('click', function (e) {
            if (e.target === dialog) { dialog.close(); return; }
            var b = e.target.closest('button');
            if (!b) return;
            dialog.close();
            if (b.value === 'ok' && pending) {
                pending.setAttribute('data-confirmed', '1');
                pending.click();
            }
        });
    }

    window.cmConfirm = function (el, opts) {
        opts = opts || {};
        if (el.getAttribute('data-confirmed')) { el.removeAttribute('data-confirmed'); return true; }
        if (typeof HTMLDialogElement === 'undefined') return window.confirm(opts.title || 'Are you sure?');
        if (!dialog) buildDialog();
        pending = el;
        dialog.querySelector('h3').textContent = opts.title || 'Are you sure?';
        dialog.querySelector('p').textContent = opts.text || '';
        var ok = dialog.querySelector('[value=ok]');
        ok.textContent = opts.ok || 'Delete';
        ok.className = opts.calm ? '' : 'btn-danger';   // "hide" is not as scary as "delete"
        dialog.showModal();
        dialog.querySelector('[value=cancel]').focus();
        return false;
    };

    /* ---------- character counters for fields with data-max ---------- */
    function initCounters() {
        each('[data-max]', function (field) {
            var max = parseInt(field.getAttribute('data-max'), 10);
            field.maxLength = max;
            var label = field.id ? document.querySelector('label[for="' + field.id + '"]') : null;
            var out = document.createElement('span');
            out.className = 'cm-counter';
            out.setAttribute('aria-hidden', 'true');
            if (label) label.appendChild(out);
            else { out.style.display = 'block'; out.style.textAlign = 'right'; field.parentNode.insertBefore(out, field.nextSibling); }
            function update() {
                var n = field.value.length;
                out.textContent = n + ' / ' + max;
                out.classList.toggle('is-near', n >= max * 0.85 && n < max);
                out.classList.toggle('is-full', n >= max);
            }
            field.addEventListener('input', update);
            update();
        });
    }

    /* ---------- textareas grow with their text ---------- */
    function initAutoGrow() {
        each('textarea[data-grow]', function (t) {
            function fit() {
                t.style.height = 'auto';
                t.style.height = Math.min(t.scrollHeight + 2, 420) + 'px';
            }
            t.addEventListener('input', fit);
            fit();
        });
    }

    /* ---------- Ctrl+Enter posts the reply / thread ---------- */
    function initShortcuts() {
        each('[data-shortcut-scope]', function (scope) {
            scope.addEventListener('keydown', function (e) {
                if ((e.ctrlKey || e.metaKey) && e.key === 'Enter') {
                    var btn = scope.querySelector('[data-primary]');
                    if (btn) { e.preventDefault(); btn.click(); }
                }
            });
        });
    }

    /* ---------- card previews on DeckDetails ---------- */
    function initFlips() {
        each('.cm-flip', function (card) {
            function flip() { card.classList.toggle('is-flipped'); }
            card.addEventListener('click', flip);
            card.addEventListener('keydown', function (e) {
                if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); flip(); }
            });
        });
        var all = document.getElementById('cmFlipAll');
        var grid = document.getElementById('cmFlips');
        if (all && grid) {
            all.addEventListener('click', function () {
                var on = grid.classList.toggle('show-answers');
                each('.cm-flip.is-flipped', function (c) { c.classList.remove('is-flipped'); }, grid);
                all.setAttribute('aria-pressed', on ? 'true' : 'false');
                all.textContent = on ? 'Show questions' : 'Show all answers';
            });
        }
    }

    /* ---------- scroll to a reply that was just posted (#c12) ---------- */
    function initNewReply() {
        var id = window.location.hash;
        if (!/^#c\d+$/.test(id)) return;
        var el = document.querySelector(id);
        if (el) el.classList.add('is-new');
    }

    document.addEventListener('DOMContentLoaded', function () {
        initCounters();
        initAutoGrow();
        initShortcuts();
        initFlips();
        initNewReply();
    });
})();
