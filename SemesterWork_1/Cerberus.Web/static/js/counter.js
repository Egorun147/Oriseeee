(function () {
    'use strict';

    document.querySelectorAll('[data-counter]').forEach(function (field) {
        var counter = document.getElementById(field.getAttribute('data-counter'));
        var max = parseInt(field.getAttribute('data-maxlength') || field.getAttribute('maxlength'), 10) || 500;

        if (!counter) {
            return;
        }

        function update() {
            var left = max - field.value.length;
            counter.textContent = field.value.length + ' / ' + max + (left < 0 ? ' — слишком длинно' : '');
            counter.classList.toggle('char-counter--warn', left >= 0 && left <= 50);
            counter.classList.toggle('char-counter--over', left < 0);
        }

        field.addEventListener('input', update);
        update();
    });
})();
