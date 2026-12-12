// jQuery Validation için Türkçe virgüllü ondalık ayraç desteği.
(function ($) {
    "use strict";

    function sayiyaCevir(deger) {
        if (typeof deger !== "string") {
            return deger;
        }

        var temiz = deger.replace(/\s/g, "");
        if (temiz.indexOf(",") !== -1) {
            return temiz.replace(/\./g, "").replace(",", ".");
        }

        return temiz;
    }

    $.validator.methods.number = function (deger, element) {
        if (this.optional(element)) {
            return true;
        }

        var normalizeEdilmis = sayiyaCevir(deger);
        return /^-?(?:\d+|\d{1,3}(?:[.,]\d{3})*)(?:[.,]\d+)?$/.test(normalizeEdilmis)
            || /^-?\d+(?:\.\d+)?$/.test(normalizeEdilmis);
    };

    $.validator.methods.range = function (deger, element, param) {
        var normalizeEdilmis = sayiyaCevir(deger);
        return this.optional(element) || (normalizeEdilmis >= param[0] && normalizeEdilmis <= param[1]);
    };
})(jQuery);
