(function () {
    'use strict';

    document.querySelectorAll('textarea[data-editor]').forEach(function (textarea) {
        var holder = document.getElementById(textarea.getAttribute('data-editor'));
        var form = textarea.form;

        if (!holder || !form) {
            return;
        }

        if (typeof window.Quill === 'undefined') {
            holder.hidden = true;
            textarea.hidden = false;
            textarea.rows = 12;
            return;
        }

        var quill = new window.Quill(holder, {
            theme: 'snow',
            modules: {
                toolbar: [
                    [{ header: [2, 3, false] }],
                    ['bold', 'italic', 'underline'],
                    [{ list: 'ordered' }, { list: 'bullet' }],
                    ['link', 'blockquote'],
                    ['clean']
                ]
            }
        });

        function sync() {
            var html = quill.root.innerHTML;
            textarea.value = quill.getText().trim().length === 0 ? '' : html;
        }

        quill.on('text-change', sync);
        form.addEventListener('submit', sync);
    });
})();
