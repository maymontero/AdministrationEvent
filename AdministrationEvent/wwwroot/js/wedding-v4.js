(() => {
  const calendar = document.querySelector('[data-add-calendar]');
  if (calendar) {
    calendar.hidden = false;
    calendar.addEventListener('click', () => {
      // RFC 5545: escape text and fold physical lines at 75 UTF-8 octets.
      const escape = value => value.replace(/\\/g, '\\\\').replace(/\r?\n/g, '\\n').replace(/,/g, '\\,').replace(/;/g, '\\;');
      const fold = line => {
        let result = '', width = 0;
        for (const char of line) {
          const length = new TextEncoder().encode(char).length;
          if (width + length > 75) { result += '\r\n '; width = 1; }
          result += char; width += length;
        }
        return result;
      };
      const data = calendar.dataset;
      const stamp = new Date().toISOString().replace(/[-:]/g, '').replace(/\.\d{3}/, '');
      const start = data.calendarConfirmed === 'true'
        ? `DTSTART:${data.calendarStart}`
        : `DTSTART;VALUE=DATE:${data.calendarDate}`;
      const lines = ['BEGIN:VCALENDAR', 'VERSION:2.0', 'PRODID:-//Momentos//Invitaciones//ES', 'CALSCALE:GREGORIAN', 'BEGIN:VEVENT',
        `UID:${data.calendarId}@momentos`, `DTSTAMP:${stamp}`, start,
        `SUMMARY:${escape(data.calendarTitle)}`, `LOCATION:${escape(data.calendarLocation)}`, 'END:VEVENT', 'END:VCALENDAR'];
      const blob = new Blob([lines.map(fold).join('\r\n') + '\r\n'], { type: 'text/calendar;charset=utf-8' });
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url; link.download = 'zenia-y-diego.ics';
      document.body.append(link); link.click(); link.remove();
      setTimeout(() => URL.revokeObjectURL(url), 1000);
    });
  }

  const accountFallback = document.querySelector('[data-account-copy-fallback]');
  const copyStatus = document.querySelector('[data-copy-status]');
  document.querySelectorAll('[data-copy-account]').forEach(button => {
    const number = button.dataset.copyAccount;
    if (!/^[0-9]+$/.test(number)) return;
    const label = button.querySelector('[data-account-copy-label]');
    let resetTimer;
    button.hidden = false;
    button.addEventListener('click', async () => {
      try {
        await navigator.clipboard.writeText(number);
        button.dataset.copied = 'true';
        label.textContent = 'Copiado';
        copyStatus.textContent = 'Número de cuenta copiado.';
        accountFallback.hidden = true;
        clearTimeout(resetTimer);
        resetTimer = setTimeout(() => {
          delete button.dataset.copied;
          label.textContent = 'Copiar';
        }, 3000);
      } catch {
        accountFallback.value = number;
        accountFallback.hidden = false;
        accountFallback.focus();
        accountFallback.select();
        copyStatus.textContent = 'Seleccioná y copiá este número de cuenta.';
      }
    });
  });

  const dietaryChoice = document.querySelector('[data-dietary-choice]');
  const dietaryDetails = document.querySelector('[data-dietary-details]');
  if (dietaryChoice && dietaryDetails) {
    const field = dietaryDetails.querySelector('[name="DietaryRestrictions"]');
    const updateDietaryDetails = () => {
      const hasRestrictions = dietaryChoice.value === 'true';
      dietaryDetails.hidden = !hasRestrictions;
      field.disabled = !hasRestrictions;
      field.required = hasRestrictions;
    };
    dietaryChoice.addEventListener('change', updateDietaryDetails);
    updateDietaryDetails();
  }

  // Reveal a few decorative elements once; keep backgrounds and form controls still.
  const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
  if (!reducedMotion.matches && 'IntersectionObserver' in window) {
    const elements = document.querySelectorAll([
      '.holy-family-art', '#ceremony-title', '#celebration-title', '.dancing-art',
      '.dress-code', '.dogs-art', '#gifts-title', '.rsvp-intro', '.footer-signature'
    ].join(','));
    const observer = new IntersectionObserver(entries => {
      entries.forEach(({ target, isIntersecting }) => {
        if (!isIntersecting) return;
        target.classList.remove('reveal-pending');
        target.classList.add('reveal-entering');
        target.addEventListener('animationend', () => target.classList.remove('reveal-entering'), { once: true });
        observer.unobserve(target);
      });
    }, { rootMargin: '0px 0px -20px 0px', threshold: 0 });

    elements.forEach(element => {
      // Preserve content already on screen, including restored scroll positions.
      if (element.getBoundingClientRect().top < window.innerHeight) return;
      element.classList.add('reveal-pending');
      observer.observe(element);
    });
    reducedMotion.addEventListener('change', event => {
      if (!event.matches) return;
      observer.disconnect();
      elements.forEach(element => element.classList.remove('reveal-pending', 'reveal-entering'));
    });
  }

})();
