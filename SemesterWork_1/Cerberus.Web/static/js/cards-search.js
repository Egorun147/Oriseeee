(function () {
    'use strict';

    var form = document.getElementById('cards-filter');
    var input = document.getElementById('cards-q');
    var kind = document.getElementById('cards-kind');
    var grid = document.getElementById('cards-grid');
    var count = document.getElementById('cards-count');
    var empty = document.getElementById('cards-empty');

    if (!form || !input || !kind || !grid || !count || !empty) {
        return;
    }

    var timer = null;
    var controller = null;

    function el(tag, className, text) {
        var node = document.createElement(tag);
        if (className) {
            node.className = className;
        }
        if (text !== undefined && text !== null) {
            node.textContent = text;
        }
        return node;
    }

    function appendEffect(effects, label, text) {
        effects.append(el('dt', null, label), el('dd', null, text));
    }

    function renderCard(card) {
        var article = el('article', 'catalog-entry');
        if (card.HasImage) {
            var img = el('img', 'catalog-entry__image');
            img.src = card.ImageUrl;
            img.alt = '';
            img.loading = 'lazy';
            article.appendChild(img);
        }

        var body = el('div', 'catalog-entry__body');
        var title = el('h2', 'catalog-entry__title');
        var link = el('a', null, card.Name);
        link.href = '/cards/view?id=' + encodeURIComponent(card.Id);
        title.appendChild(link);

        var meta = el('p', 'catalog-entry__meta');
        meta.append(
            el('span', 'wiki-tag', card.Kind),
            el('span', null, card.Expansion),
            el('span', null, 'Копий: ' + card.Copies)
        );

        var effects = el('div', 'card-effects');
        if (card.HasSimple) {
            var simple = el('dl', 'card-effects__rows');
            appendEffect(simple, 'Простой эффект', card.SimpleText);
            effects.append(simple, el('h3', 'card-effects__divider', 'Усиление'));
        }
        var paid = el('dl', 'card-effects__rows');
        appendEffect(paid, 'Цена', card.CostText);
        appendEffect(paid, 'Эффект', card.AdvancedText);
        effects.appendChild(paid);

        body.append(title, meta, effects);
        article.appendChild(body);
        return article;
    }

    function render(data) {
        var fragment = document.createDocumentFragment();
        (data.Cards || []).forEach(function (card) { fragment.appendChild(renderCard(card)); });
        grid.replaceChildren(fragment);
        count.textContent = 'Найдено: ' + data.Count;
        empty.hidden = data.Count > 0;
    }

    function search() {
        var params = new URLSearchParams();
        if (input.value.trim()) {
            params.set('q', input.value.trim());
        }
        if (kind.value) {
            params.set('kind', kind.value);
        }

        if (controller) {
            controller.abort();
        }
        controller = new AbortController();
        count.textContent = 'Поиск…';

        fetch('/cards/search?' + params.toString(), {
            headers: { 'Accept': 'application/json' },
            signal: controller.signal
        })
            .then(function (response) {
                if (!response.ok) {
                    throw new Error('HTTP ' + response.status);
                }
                return response.json();
            })
            .then(function (data) {
                render(data);
                var query = params.toString();
                history.replaceState(null, '', '/cards/list' + (query ? '?' + query : ''));
            })
            .catch(function (error) {
                if (error.name !== 'AbortError') {
                    count.textContent = 'Не удалось выполнить поиск, попробуйте ещё раз';
                }
            });
    }

    input.addEventListener('input', function () {
        clearTimeout(timer);
        timer = setTimeout(search, 300);
    });
    kind.addEventListener('change', search);
    form.addEventListener('submit', function (event) {
        event.preventDefault();
        clearTimeout(timer);
        search();
    });
})();
