(function () {
    const nav = document.getElementById("mainNav");
    const toggle = document.getElementById("navToggle");
    const progress = document.getElementById("pageProgress");
    const backTop = document.getElementById("backTop");
    const topbar = document.querySelector(".topbar");

    window.toggleNav = function () {
        if (!nav || !toggle) return;
        const open = nav.classList.toggle("open");
        toggle.setAttribute("aria-expanded", open ? "true" : "false");
        toggle.setAttribute("aria-label", open ? "Close navigation" : "Open navigation");
        document.body.classList.toggle("nav-open", open);
    };
    toggle?.addEventListener("click", window.toggleNav);

    document.querySelectorAll("#mainNav a").forEach(link => link.addEventListener("click", () => {
        nav?.classList.remove("open"); toggle?.setAttribute("aria-expanded", "false"); document.body.classList.remove("nav-open");
    }));

    function updateScrollUI() {
        const scrollTop = window.scrollY || document.documentElement.scrollTop;
        const height = document.documentElement.scrollHeight - window.innerHeight;
        if (progress) progress.style.width = `${height > 0 ? Math.min(100, (scrollTop / height) * 100) : 0}%`;
        topbar?.classList.toggle("scrolled", scrollTop > 12);
        backTop?.classList.toggle("show", scrollTop > 500);
    }
    window.addEventListener("scroll", updateScrollUI, { passive: true });
    updateScrollUI();
    backTop?.addEventListener("click", () => window.scrollTo({top:0, behavior:"smooth"}));

    // Reveal content automatically, including cards that did not explicitly opt in.
    document.querySelectorAll(".section-head,.category-card,.stat-card,.forum-card,.table-wrap,.payment-card,.assessment-cards .card").forEach((el,i) => {
        if (!el.classList.contains("reveal")) { el.classList.add("reveal"); if (i % 4) el.style.transitionDelay = `${Math.min(i % 4, 3) * 55}ms`; }
    });
    const revealItems = document.querySelectorAll(".reveal");
    if ("IntersectionObserver" in window) {
        const observer = new IntersectionObserver((entries, obs) => {
            entries.forEach(entry => { if (entry.isIntersecting) { entry.target.classList.add("is-visible"); obs.unobserve(entry.target); } });
        }, { threshold:.08, rootMargin:"0px 0px -35px 0px" });
        revealItems.forEach(item => observer.observe(item));
    } else revealItems.forEach(item => item.classList.add("is-visible"));

    // Premium-feeling button ripples.
    document.querySelectorAll(".btn").forEach(btn => {
        btn.addEventListener("click", function(e) {
            const rect = this.getBoundingClientRect();
            const dot = document.createElement("span"); dot.className = "js-ripple";
            const size = Math.max(rect.width, rect.height); dot.style.width = dot.style.height = `${size}px`;
            dot.style.left = `${e.clientX - rect.left - size/2}px`; dot.style.top = `${e.clientY - rect.top - size/2}px`;
            this.appendChild(dot); setTimeout(() => dot.remove(), 600);
        });
    });

    // Subtle 3D movement on desktop only; disabled for reduced motion/touch.
    const canTilt = window.matchMedia("(pointer:fine) and (prefers-reduced-motion:no-preference)").matches;
    if (canTilt) {
        document.querySelectorAll(".resource-card, .category-card, .stat-card").forEach(card => {
            card.addEventListener("pointermove", e => {
                const r = card.getBoundingClientRect();
                const x = (e.clientX-r.left)/r.width-.5, y = (e.clientY-r.top)/r.height-.5;
                card.style.transform = `perspective(900px) rotateX(${(-y*2.2).toFixed(2)}deg) rotateY(${(x*2.2).toFixed(2)}deg) translateY(-5px)`;
            });
            card.addEventListener("pointerleave", () => card.style.transform = "");
        });
    }

    // Keyboard-friendly resource search shortcut.
    document.addEventListener("keydown", e => {
        if (e.key === "/" && !/INPUT|TEXTAREA|SELECT/.test(document.activeElement?.tagName || "")) {
            const search = document.querySelector('input[name="search"]');
            if (search) { e.preventDefault(); search.focus(); }
        }
        if (e.key === "Escape" && nav?.classList.contains("open")) window.toggleNav();
    });

    // Image fallback: broken remote thumbnails become a clean branded tile.
    document.querySelectorAll("img").forEach(img => img.addEventListener("error", function () {
        if (this.dataset.fallback) return;
        this.dataset.fallback = "1";
        this.removeAttribute("src");
        this.alt = this.alt || "Learning resource";
        this.style.objectFit = "contain";
        this.style.padding = "28px";
        this.style.background = "linear-gradient(135deg,#eef4ff,#f8fafc)";
    }));

    window.showCheck = function (btn) {
        const el = document.getElementById("reflection"); if (!el) return;
        el.hidden = false; btn.disabled = true; btn.textContent = "Reflection tip revealed ✓";
        el.animate([{opacity:0,transform:"translateY(-5px)"},{opacity:1,transform:"translateY(0)"}],{duration:280,easing:"ease-out"});
    };

    document.addEventListener("DOMContentLoaded", () => {
        document.querySelectorAll("form").forEach(form => form.addEventListener("submit", e => {
            if (form.checkValidity() === false) { e.preventDefault(); form.reportValidity(); }
        }));
        document.querySelectorAll("input, textarea, select").forEach(field => {
            field.addEventListener("focus", () => field.closest("label")?.classList.add("field-focus"));
            field.addEventListener("blur", () => field.closest("label")?.classList.remove("field-focus"));
        });
    });
})();

window.togglePassword = function (id, button) {
    const input = document.getElementById(id); if (!input) return;
    const visible = input.type === "text"; input.type = visible ? "password" : "text";
    button.textContent = visible ? "Show" : "Hide"; button.setAttribute("aria-label", visible ? "Show password" : "Hide password");
};

document.addEventListener("DOMContentLoaded", () => {
    const password = document.getElementById("password"); const hint = document.getElementById("passwordHint");
    if (password && hint) password.addEventListener("input", () => {
        const value = password.value;
        if (!value) { hint.textContent = "Use 8+ characters"; return; }
        const score=(value.length>=8?1:0)+(/[A-Z]/.test(value)?1:0)+(/[0-9]/.test(value)?1:0)+(/[^A-Za-z0-9]/.test(value)?1:0);
        hint.textContent=score>=3?"Good password":score===2?"Add a number or symbol for a stronger password":"Try 8+ characters with numbers and symbols";
    });
    const currentPath=window.location.pathname.toLowerCase();
    document.querySelectorAll("#mainNav > a").forEach(link=>{
        const href=(link.getAttribute("href")||"").toLowerCase();
        if(href&&href!=="/"&&currentPath.startsWith(href)) link.classList.add("active-nav");
        else if(href==="/"&&currentPath==="/") link.classList.add("active-nav");
    });
});


/* Product interactions — counters, visual lightbox and subtle pointer depth. */
document.addEventListener("DOMContentLoaded", () => {
  const counters = document.querySelectorAll(".count-up[data-count]");
  if (counters.length && "IntersectionObserver" in window) {
    const counterObserver = new IntersectionObserver(entries => {
      entries.forEach(entry => {
        if (!entry.isIntersecting) return;
        const el = entry.target;
        const target = Number(el.dataset.count || 0);
        const suffix = el.dataset.suffix || "";
        const duration = 900;
        const start = performance.now();
        const tick = now => {
          const p = Math.min(1, (now - start) / duration);
          const eased = 1 - Math.pow(1 - p, 3);
          el.textContent = `${Math.round(target * eased)}${suffix}`;
          if (p < 1) requestAnimationFrame(tick);
        };
        requestAnimationFrame(tick);
        counterObserver.unobserve(el);
      });
    }, {threshold:.7});
    counters.forEach(c => counterObserver.observe(c));
  }

  const tiles = document.querySelectorAll("[data-lightbox]");
  if (tiles.length) {
    let modal;
    const closeModal = () => { if (modal) { modal.remove(); modal = null; document.body.classList.remove("lightbox-open"); } };
    tiles.forEach(tile => tile.addEventListener("click", () => {
      const img = tile.querySelector("img"); if (!img) return;
      modal = document.createElement("div");
      modal.className = "visual-lightbox";
      modal.innerHTML = `<button type="button" class="visual-lightbox-close" aria-label="Close image">×</button><img src="${img.currentSrc || img.src}" alt="${img.alt || "Learning visual"}"><div class="visual-lightbox-caption">${img.alt || "TheLearningParadise visual"}</div>`;
      document.body.appendChild(modal); document.body.classList.add("lightbox-open");
      modal.addEventListener("click", e => { if (e.target === modal || e.target.classList.contains("visual-lightbox-close")) closeModal(); });
    }));
    document.addEventListener("keydown", e => { if (e.key === "Escape") closeModal(); });
  }

  const hero = document.querySelector(".hero");
  if (hero && window.matchMedia("(pointer:fine) and (prefers-reduced-motion:no-preference)").matches) {
    hero.addEventListener("pointermove", e => {
      const r = hero.getBoundingClientRect();
      const x = (e.clientX-r.left)/r.width-.5, y = (e.clientY-r.top)/r.height-.5;
      hero.querySelector(".hero-panel")?.style.setProperty("transform", `rotate(.7deg) translate(${(x*7).toFixed(1)}px,${(y*5).toFixed(1)}px)`);
    });
    hero.addEventListener("pointerleave", () => hero.querySelector(".hero-panel")?.style.setProperty("transform", "rotate(.7deg)"));
  }
});


// Short brand intro on page entry; respects reduced-motion preferences.
document.addEventListener("DOMContentLoaded", () => {
  const intro = document.getElementById("brandIntro");
  if (!intro) return;
  try { if (sessionStorage.getItem("tlp-brand-intro-seen")) { intro.remove(); return; } sessionStorage.setItem("tlp-brand-intro-seen", "1"); } catch (_) {}
  if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) { intro.remove(); return; }
  window.setTimeout(() => { intro.classList.add("brand-intro-out"); window.setTimeout(() => intro.remove(), 550); }, 1050);
});
