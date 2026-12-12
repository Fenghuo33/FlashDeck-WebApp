/* FlashDeck - Part B (My decks and cards) client-side behaviour.
   Plain JavaScript, no build step. Every feature looks for its own data-* hook,
   so the same file can be loaded on MyDecks, DeckEdit and ManageCards. */
(function () {
    'use strict';

    function each(selector, fn, root) {
        Array.prototype.forEach.call((root || document).querySelectorAll(selector), fn);
    }

    // Tags are typed as "biology, exam". Same rules as DeckTools.SplitTags on the server.
    function splitTags(text) {
        var seen = {}, out = [];
        (text || '').split(',').forEach(function (t) {
            t = t.trim().toLowerCase().replace(/\s+/g, ' ');
            if (t && !seen[t]) { seen[t] = true; out.push(t); }
        });
        return out;
    }

    // Dark text on light covers, white text on dark covers (matches DeckTools.InkFor).
    function inkFor(hex) {
        var m = /^#([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/i.exec(hex || '');
        if (!m) return '#ffffff';
        var l = (0.299 * parseInt(m[1], 16) + 0.587 * parseInt(m[2], 16) + 0.114 * parseInt(m[3], 16)) / 255;
        return l > 0.62 ? '#1f1a3d' : '#ffffff';
    }

    /* ---------- confirm dialog ----------
       Used as OnClientClick="return dkConfirm(this, {...})". The first click opens
       the dialog and cancels the postback. Pressing the red button marks the
       control as confirmed and clicks it again, which then posts back normally. */
    var dialog, pending;

    function buildDialog() {
        dialog = document.createElement('dialog');
        dialog.className = 'dk-dialog';
        dialog.innerHTML =
            '<div class="dk-dialog-body"><h3></h3><p class="dk-dialog-name"></p><p class="dk-dialog-text"></p></div>' +
            '<div class="dk-dialog-actions">' +
            '<button type="button" class="btn-secondary" value="cancel">Keep it</button>' +
            '<button type="button" class="btn-danger" value="ok"></button></div>';
        document.body.appendChild(dialog);
        dialog.addEventListener('click', function (e) {
            if (e.target === dialog) { dialog.close(); return; }   // clicked the backdrop
            var b = e.target.closest('button');
            if (!b) return;
            dialog.close();
            if (b.value === 'ok' && pending) {
                pending.setAttribute('data-confirmed', '1');
                pending.click();
            }
        });
    }

    window.dkConfirm = function (el, opts) {
        opts = opts || {};
        if (el.getAttribute('data-confirmed')) { el.removeAttribute('data-confirmed'); return true; }
        if (typeof HTMLDialogElement === 'undefined') return window.confirm(opts.title || 'Are you sure?');
        if (!dialog) buildDialog();
        pending = el;

        var name = opts.name || '';
        if (!name) {
            var holder = el.closest('.dk-card, .dk-cardrow');
            var nameEl = holder ? holder.querySelector('h3, .dk-q') : null;
            if (nameEl) name = nameEl.textContent.trim();
        }
        if (name.length > 90) name = name.substring(0, 88) + '…';

        dialog.querySelector('h3').textContent = opts.title || 'Are you sure?';
        dialog.querySelector('.dk-dialog-name').textContent = name ? '“' + name + '”' : '';
        dialog.querySelector('.dk-dialog-text').textContent = opts.text || '';
        dialog.querySelector('[value=ok]').textContent = opts.ok || 'Delete';
        dialog.showModal();
        dialog.querySelector('[value=cancel]').focus();
        return false;
    };

    // CustomValidator ClientValidationFunction for the tags box on DeckEdit.
    window.dkValidateTags = function (source, args) {
        var list = splitTags(args.Value);
        args.IsValid = list.length <= 5 && list.every(function (t) { return t.length <= 24; });
    };

    /* ---------- "more" menus on deck tiles ---------- */
    function initMenus() {
        document.addEventListener('click', function (e) {
            each('details.dk-more[open]', function (d) { if (!d.contains(e.target)) d.removeAttribute('open'); });
        });
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') each('details.dk-more[open]', function (d) { d.removeAttribute('open'); });
        });
    }

    /* ---------- character counters for any field with data-max ---------- */
    function initCounters() {
        each('[data-max]', function (field) {
            var max = parseInt(field.getAttribute('data-max'), 10);
            field.maxLength = max;   // textareas do not get maxlength from ASP.NET
            var label = field.id ? document.querySelector('label[for="' + field.id + '"]') : null;
            if (!label) return;
            var out = document.createElement('span');
            out.className = 'dk-counter';
            out.setAttribute('aria-hidden', 'true');
            label.appendChild(out);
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

    /* ---------- stats count up from zero ---------- */
    function initCountUp() {
        if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
        each('.dk-countup', function (el) {
            var target = parseInt(el.textContent, 10);
            if (!target) return;
            var start = null, duration = 650 + Math.min(target, 80) * 7;
            el.textContent = '0';
            function step(t) {
                if (!start) start = t;
                var p = Math.min((t - start) / duration, 1);
                el.textContent = Math.round(target * (1 - Math.pow(1 - p, 3)));
                if (p < 1) window.requestAnimationFrame(step);
            }
            window.requestAnimationFrame(step);
        });
    }

    /* ---------- flip card + live mirror of the question / answer boxes ---------- */
    function initFlip() {
        var flipper = document.querySelector('[data-flip]');
        if (flipper) {
            var flip = function () { flipper.classList.toggle('is-flipped'); };
            flipper.addEventListener('click', flip);
            flipper.addEventListener('keydown', function (e) {
                if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); flip(); }
            });
        }
        each('[data-mirror]', function (field) {
            var side = field.getAttribute('data-mirror');
            var target = document.querySelector('[data-mirror-target="' + side + '"]');
            if (!target) return;
            var empty = target.getAttribute('data-empty') || '';
            function sync() {
                var v = field.value.trim();
                target.textContent = v || empty;
                target.classList.toggle('is-placeholder', !v);
                target.parentNode.classList.toggle('is-long', v.length > 150);
            }
            field.addEventListener('input', sync);
            // typing the answer turns the card over, typing the question turns it back
            field.addEventListener('focus', function () {
                if (flipper) flipper.classList.toggle('is-flipped', side === 'back');
            });
            sync();
        });
    }

    /* ---------- Ctrl+Enter inside the card editor saves the card ---------- */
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

    /* ---------- drag to reorder (SortableJS) ---------- */
    function initSortable() {
        var list = document.getElementById('dkCards');
        var bar = document.getElementById('dkOrderBar');
        if (!list || !bar) return;
        var field = document.getElementById(bar.getAttribute('data-field'));
        var hint = document.getElementById('dkDragHint');

        if (!window.Sortable || list.children.length < 2 || !field) {
            document.documentElement.classList.add('dk-nodrag');
            if (hint) hint.hidden = true;
            return;
        }

        function ids() {
            return Array.prototype.map.call(list.children, function (li) { return li.getAttribute('data-id'); });
        }
        function renumber() {
            each('.dk-num', function (n, i) { n.textContent = i + 1; }, list);
        }
        var original = ids();

        window.Sortable.create(list, {
            handle: '.dk-handle',
            animation: 180,
            ghostClass: 'is-ghost',
            chosenClass: 'is-chosen',
            onEnd: function () {
                var now = ids();
                renumber();
                field.value = now.join(',');
                bar.classList.toggle('is-on', now.join(',') !== original.join(','));
            }
        });

        var undo = document.getElementById('dkUndoOrder');
        if (undo) undo.addEventListener('click', function () {
            original.forEach(function (id) { list.appendChild(list.querySelector('[data-id="' + id + '"]')); });
            renumber();
            field.value = '';
            bar.classList.remove('is-on');
        });
    }

    /* ---------- quick filter over the card list ---------- */
    function initCardFilter() {
        var box = document.getElementById('dkCardFilter');
        var list = document.getElementById('dkCards');
        var none = document.getElementById('dkNoMatch');
        if (!box || !list) return;
        box.addEventListener('input', function () {
            var q = box.value.trim().toLowerCase(), shown = 0;
            Array.prototype.forEach.call(list.children, function (li) {
                var hit = !q || li.textContent.toLowerCase().indexOf(q) >= 0;
                li.hidden = !hit;
                if (hit) shown++;
            });
            if (none) none.hidden = shown > 0;
            list.classList.toggle('is-filtered', q.length > 0);
        });
    }

    /* ---------- deck details: live preview, colour swatches, tag suggestions ---------- */
    function initDeckPreview() {
        var preview = document.getElementById('dkPreview');
        if (!preview) return;

        var title = document.querySelector('[data-preview=title]');
        var desc = document.querySelector('[data-preview=desc]');
        var tags = document.querySelector('[data-preview=tags]');
        var pTitle = document.getElementById('dkPrevTitle');
        var pDesc = document.getElementById('dkPrevDesc');
        var pTags = document.getElementById('dkPrevTags');

        function renderText() {
            pTitle.textContent = title.value.trim() || 'Untitled deck';
            var d = desc.value.trim();
            pDesc.textContent = d || 'No description yet.';
            pDesc.classList.toggle('is-empty', !d);
        }
        function renderTags() {
            var list = splitTags(tags.value);
            pTags.innerHTML = '';
            list.slice(0, 4).forEach(function (t) {
                var li = document.createElement('li');
                li.className = 'dk-tag';
                li.textContent = t;
                pTags.appendChild(li);
            });
            if (list.length > 4) {
                var more = document.createElement('li');
                more.className = 'dk-tag-more';
                more.textContent = '+' + (list.length - 4);
                pTags.appendChild(more);
            }
            each('.dk-suggest', function (b) { b.classList.toggle('is-used', list.indexOf(b.getAttribute('data-tag')) >= 0); });
        }
        title.addEventListener('input', renderText);
        desc.addEventListener('input', renderText);
        tags.addEventListener('input', renderTags);
        renderText();
        renderTags();

        each('.dk-suggest', function (b) {
            b.addEventListener('click', function () {
                var list = splitTags(tags.value);
                var t = b.getAttribute('data-tag');
                if (list.indexOf(t) < 0 && list.length < 5) {
                    list.push(t);
                    tags.value = list.join(', ');
                    renderTags();
                }
            });
        });

        var box = document.querySelector('[data-swatches]');
        if (!box) return;
        var field = document.getElementById(box.getAttribute('data-field'));
        var custom = document.getElementById('dkCustomColour');
        var customWrap = custom ? custom.parentNode : null;

        function setColour(hex) {
            hex = hex.toLowerCase();
            field.value = hex;
            preview.style.setProperty('--cover', hex);
            preview.style.setProperty('--ink', inkFor(hex));
            var matched = false;
            each('.dk-swatch[data-colour]', function (b) {
                var on = b.getAttribute('data-colour').toLowerCase() === hex;
                if (on) matched = true;
                b.setAttribute('aria-pressed', on ? 'true' : 'false');
            }, box);
            if (customWrap) customWrap.classList.toggle('is-on', !matched);
            if (custom) custom.value = hex;
        }
        box.addEventListener('click', function (e) {
            var b = e.target.closest('[data-colour]');
            if (b) setColour(b.getAttribute('data-colour'));
        });
        if (custom) custom.addEventListener('input', function () { setColour(custom.value); });
        if (/^#[0-9a-f]{6}$/i.test(field.value)) setColour(field.value);
    }

    document.addEventListener('DOMContentLoaded', function () {
        initMenus();
        initCounters();
        initCountUp();
        initFlip();
        initShortcuts();
        initSortable();
        initCardFilter();
        initDeckPreview();
    });
})();
