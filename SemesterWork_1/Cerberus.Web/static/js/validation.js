(function () {
    'use strict';

    function plainText(html) {
        var div = document.createElement('div');
        div.innerHTML = html;
        return (div.textContent || '').trim();
    }

    function errorBox(form, field) {
        return form.querySelector('[data-error-for="' + field.name + '"]');
    }

    function check(form, field) {
        var value = field.value;
        var text = field.hasAttribute('data-editor') ? plainText(value) : value.trim();
        var message = field.getAttribute('data-message') || 'Проверьте поле';
        var error = '';

        if (field.hasAttribute('data-required') && text.length === 0) {
            error = field.getAttribute('data-required-message') || message;
        } else if (text.length > 0 && field.hasAttribute('data-pattern')) {
            var pattern;
            try {
                pattern = new RegExp(field.getAttribute('data-pattern'));
            } catch (e) {
                pattern = null;
            }
            if (pattern && !pattern.test(value.trim())) {
                error = message;
            }
        }

        if (!error && field.hasAttribute('data-maxlength')) {
            var max = parseInt(field.getAttribute('data-maxlength'), 10);
            if (!isNaN(max) && value.length > max) {
                error = 'Не больше ' + max + ' символов';
            }
        }

        if (!error && field.hasAttribute('data-match')) {
            var other = form.querySelector('[name="' + field.getAttribute('data-match') + '"]');
            if (other && other.value !== value) {
                error = message;
            }
        }

        var box = errorBox(form, field);
        if (box) {
            box.textContent = error;
        }
        field.classList.toggle('is-invalid', error !== '');
        if (error) {
            field.setAttribute('aria-invalid', 'true');
        } else {
            field.removeAttribute('aria-invalid');
        }
        return error === '';
    }

    function fields(form) {
        return Array.prototype.filter.call(form.elements, function (el) {
            return el.name && (el.hasAttribute('data-required') || el.hasAttribute('data-pattern') ||
                el.hasAttribute('data-maxlength') || el.hasAttribute('data-match'));
        });
    }

    document.querySelectorAll('form[data-validate]').forEach(function (form) {
        fields(form).forEach(function (field) {
            field.addEventListener('blur', function () { check(form, field); });
            field.addEventListener('input', function () {
                if (field.classList.contains('is-invalid')) {
                    check(form, field);
                }
            });
        });

        form.addEventListener('submit', function (event) {
            var firstInvalid = null;
            fields(form).forEach(function (field) {
                if (!check(form, field) && !firstInvalid) {
                    firstInvalid = field;
                }
            });
            if (firstInvalid) {
                event.preventDefault();
                if (firstInvalid.type !== 'hidden' && !firstInvalid.hidden) {
                    firstInvalid.focus();
                }
            }
        });
    });
})();
