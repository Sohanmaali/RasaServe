/* Saffron theme — mobile drawer, sticky header state, scroll reveal, today's hours.
   No dependencies: the theme ships without jQuery or Bootstrap. */
(function () {
    "use strict";

    // --- mobile drawer -----------------------------------------------------
    var burger = document.querySelector("[data-sf-burger]");
    var drawer = document.querySelector("[data-sf-drawer]");

    if (burger && drawer) {
        burger.addEventListener("click", function () {
            var open = drawer.getAttribute("data-sf-open") === "true";
            drawer.setAttribute("data-sf-open", open ? "false" : "true");
            burger.setAttribute("aria-expanded", open ? "false" : "true");
        });

        drawer.addEventListener("click", function (event) {
            if (event.target.tagName === "A") {
                drawer.setAttribute("data-sf-open", "false");
                burger.setAttribute("aria-expanded", "false");
            }
        });
    }

    // --- sticky header hairline -------------------------------------------
    var header = document.querySelector("[data-sf-header]");

    if (header) {
        var setStuck = function () {
            header.setAttribute("data-sf-stuck", window.scrollY > 8 ? "true" : "false");
        };

        setStuck();
        window.addEventListener("scroll", setStuck, { passive: true });
    }

    // --- scroll reveal ------------------------------------------------------
    var revealables = document.querySelectorAll("[data-sf-reveal]");

    if (revealables.length) {
        if (!("IntersectionObserver" in window)) {
            revealables.forEach(function (element) {
                element.classList.add("is-visible");
            });
        } else {
            var observer = new IntersectionObserver(function (entries) {
                entries.forEach(function (entry) {
                    if (entry.isIntersecting) {
                        entry.target.classList.add("is-visible");
                        observer.unobserve(entry.target);
                    }
                });
            }, { rootMargin: "0px 0px -10% 0px" });

            revealables.forEach(function (element) {
                observer.observe(element);
            });
        }
    }

    // --- highlight today's row in the hours table ---------------------------
    var todayRow = document.querySelector("[data-sf-day=\"" + new Date().getDay() + "\"]");

    if (todayRow) {
        todayRow.setAttribute("data-sf-today", "true");
    }
})();
