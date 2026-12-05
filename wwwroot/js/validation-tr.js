/* Türkçe istemci tarafı doğrulama mesajları (jQuery Validation) */
(function ($) {
    if (!$ || !$.validator) {
        return;
    }

    $.extend($.validator.messages, {
        required: "Bu alan zorunludur.",
        remote: "Lütfen bu alanı düzeltin.",
        email: "Geçerli bir e-posta adresi girin.",
        url: "Geçerli bir adres girin.",
        date: "Geçerli bir tarih girin.",
        dateISO: "Geçerli bir tarih girin (YYYY-AA-GG).",
        number: "Lütfen geçerli bir sayı girin.",
        digits: "Lütfen sadece rakam girin.",
        creditcard: "Lütfen geçerli bir kart numarası girin.",
        equalTo: "Lütfen aynı değeri tekrar girin.",
        extension: "Lütfen geçerli uzantıya sahip bir dosya seçin.",
        maxlength: $.validator.format("En fazla {0} karakter girebilirsiniz."),
        minlength: $.validator.format("En az {0} karakter girmelisiniz."),
        rangelength: $.validator.format("Lütfen {0} ile {1} karakter arasında girin."),
        range: $.validator.format("Lütfen {0} ile {1} arasında bir değer girin."),
        max: $.validator.format("Lütfen {0} değerinden küçük veya eşit bir değer girin."),
        min: $.validator.format("Lütfen {0} değerinden büyük veya eşit bir değer girin."),
        step: $.validator.format("Lütfen {0} değerinin katlarında bir sayı girin."),
        pattern: "Lütfen istenen biçimde girin."
    });
})(window.jQuery);
