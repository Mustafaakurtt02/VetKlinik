// VetKlinik genel front-end kodu (jQuery)
// Her sayfada çalışır; ilgili öğe sayfada yoksa hiçbir şey yapmaz.

$(function () {

    // 1) Başarı mesajları 5 saniye sonra yavaşça kaybolur
    //    (hata ve doğrulama mesajları kalır)
    $('.alert-success').delay(5000).fadeOut(400);

    // 2) Uzun tablolara (6+ satır) canlı arama kutusu ekle
    $('table.table').each(function () {
        var $table = $(this);
        var $rows = $table.find('tbody tr');
        if ($rows.length < 6) return;

        var $box = $('<div class="table-filter mb-2" style="max-width:320px"></div>')
            .append('<input type="search" class="form-control" placeholder="Tabloda ara..." aria-label="Tabloda ara" />');
        var $empty = $('<p class="text-muted d-none">Aramanızla eşleşen kayıt yok.</p>');

        var $anchor = $table.closest('.table-responsive');
        if (!$anchor.length) $anchor = $table;
        $box.insertBefore($anchor);
        $empty.insertAfter($anchor);

        $box.find('input').on('input', function () {
            var q = $.trim($(this).val()).toLocaleLowerCase('tr');
            var visible = 0;
            $rows.each(function () {
                var match = $(this).text().toLocaleLowerCase('tr').indexOf(q) !== -1;
                $(this).toggle(match);
                if (match) visible++;
            });
            $empty.toggleClass('d-none', visible > 0);
        });
    });

    // 3) Sınırı olan metin alanlarının altına karakter sayacı ekle
    $('textarea[maxlength]').each(function () {
        var $ta = $(this);
        var max = parseInt($ta.attr('maxlength'), 10);
        var $counter = $('<div class="form-text text-end"></div>').insertAfter($ta);

        function update() {
            $counter.text($ta.val().length + ' / ' + max);
        }
        $ta.on('input', update);
        update();
    });

    // 4) data-confirm özelliği olan formlarda Bootstrap onay penceresi göster
    var $modal = $(
        '<div class="modal fade" tabindex="-1" aria-hidden="true">' +
        '  <div class="modal-dialog modal-dialog-centered">' +
        '    <div class="modal-content">' +
        '      <div class="modal-header">' +
        '        <h5 class="modal-title">Onay</h5>' +
        '        <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Kapat"></button>' +
        '      </div>' +
        '      <div class="modal-body"></div>' +
        '      <div class="modal-footer">' +
        '        <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Vazgeç</button>' +
        '        <button type="button" class="btn btn-danger confirm-ok">Evet</button>' +
        '      </div>' +
        '    </div>' +
        '  </div>' +
        '</div>'
    ).appendTo('body');

    var confirmModal = new bootstrap.Modal($modal[0]);
    var pendingForm = null;

    $(document).on('submit', 'form[data-confirm]', function (e) {
        e.preventDefault();
        pendingForm = this;
        $modal.find('.modal-body').text($(this).data('confirm'));
        confirmModal.show();
    });

    $modal.find('.confirm-ok').on('click', function () {
        if (!pendingForm) return;
        confirmModal.hide();
        pendingForm.submit();   // doğrudan gönderim: onay penceresini tekrar tetiklemez
    });
});
