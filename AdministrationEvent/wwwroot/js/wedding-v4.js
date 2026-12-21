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
    let resetTimer;
    button.hidden = false;
    button.addEventListener('click', async () => {
      try {
        await navigator.clipboard.writeText(number);
        button.dataset.copied = 'true';
        copyStatus.textContent = 'Número de cuenta copiado.';
        accountFallback.hidden = true;
        clearTimeout(resetTimer);
        resetTimer = setTimeout(() => { delete button.dataset.copied; }, 2000);
      } catch {
        accountFallback.value = number;
        accountFallback.hidden = false;
        accountFallback.focus();
        accountFallback.select();
        copyStatus.textContent = 'Seleccioná y copiá este número de cuenta.';
      }
    });
  });

  const copy = document.querySelector('[data-copy-bank]');
  const fallback = document.querySelector('[data-bank-fallback]');
  if (copy && fallback) {
    copy.hidden = false;
    const status = document.querySelector('[data-copy-status]');
    const label = copy.querySelector('[data-copy-label]');
    copy.addEventListener('click', async () => {
      try {
        await navigator.clipboard.writeText(fallback.value.trim());
        label.textContent = 'Datos copiados';
        status.textContent = 'Los datos bancarios se copiaron.';
        fallback.hidden = true;
        if (accountFallback) accountFallback.hidden = true;
      } catch {
        fallback.hidden = false;
        fallback.focus(); fallback.select();
        status.textContent = 'Seleccioná y copiá estos datos.';
      }
    });
  }
})();
