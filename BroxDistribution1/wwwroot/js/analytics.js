// Sends the site's conversion events to whichever analytics provider the layout loaded.
// Events: contact_form_submit, phone_click, email_click, quote_request.
(function () {
    "use strict";

    function track(name, props) {
        props = props || {};
        try {
            if (typeof window.gtag === "function") {
                window.gtag("event", name, props);
            } else if (typeof window.plausible === "function") {
                window.plausible(name, { props: props });
            } else if (window.umami && typeof window.umami.track === "function") {
                window.umami.track(name, props);
            }
        } catch (e) {
            // Analytics must never break the page.
        }
    }

    document.addEventListener("click", function (event) {
        var link = event.target.closest("a, button");
        if (!link) return;

        var explicit = link.getAttribute("data-track");
        if (explicit) {
            track(explicit, { label: link.getAttribute("data-track-label") || "" });
            return;
        }

        var href = link.getAttribute("href") || "";
        if (href.indexOf("tel:") === 0) track("phone_click");
        else if (href.indexOf("mailto:") === 0) track("email_click");
    });

    // The thank-you page carries data-track-on-load="contact_form_submit".
    document.addEventListener("DOMContentLoaded", function () {
        document.querySelectorAll("[data-track-on-load]").forEach(function (el) {
            track(el.getAttribute("data-track-on-load"));
        });
    });
})();
