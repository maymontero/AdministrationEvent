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
    const attending = dietaryChoice.closest('form').querySelector('[name="Attending"]');
    const question = dietaryChoice.closest('.form-field');
    const updateDietaryDetails = () => {
      const isAttending = attending?.value !== 'false';
      question.hidden = !isAttending;
      dietaryChoice.disabled = !isAttending;
      dietaryChoice.required = isAttending;
      const hasRestrictions = isAttending && dietaryChoice.value === 'true';
      dietaryDetails.hidden = !hasRestrictions;
      field.disabled = !hasRestrictions;
      field.required = hasRestrictions;
    };
    dietaryChoice.addEventListener('change', updateDietaryDetails);
    attending?.addEventListener('change', updateDietaryDetails);
    updateDietaryDetails();
  }

  const companionForm = document.querySelector('[data-companion-form]');
  if (companionForm) {
    const attending = companionForm.querySelector('[name="Attending"]');
    const section = companionForm.querySelector('[data-companion-section]');
    const choices = Array.from(companionForm.querySelectorAll('[name="HasCompanions"]'));
    const details = companionForm.querySelector('[data-companion-details]');
    const list = companionForm.querySelector('[data-companion-list]');
    const template = companionForm.querySelector('[data-companion-template]');
    const add = companionForm.querySelector('[data-add-companion]');
    const total = companionForm.querySelector('[data-companion-total]');
    const submit = companionForm.querySelector('[data-companion-submit]');
    const suffixes = { Name: 'name', IsMinor: 'minor', Age: 'age', DietaryRestrictions: 'dietary' };
    const cards = () => Array.from(list.querySelectorAll('[data-companion-card]'));
    const hasCompanions = () => choices.some(choice => choice.checked && choice.value === 'true');
    const appendCard = () => list.append(template.content.cloneNode(true));

    const updateCompanions = () => {
      const isAttending = attending.value !== 'false';
      const showDetails = isAttending && hasCompanions();
      section.hidden = !isAttending;
      choices.forEach(choice => { choice.disabled = !isAttending; });
      details.hidden = !showDetails;
      const people = cards();
      people.forEach((card, index) => {
        card.querySelector('[data-companion-title]').textContent = `Acompañante ${index + 1}`;
        card.querySelector('[data-remove-companion]').setAttribute('aria-label', `Quitar acompañante ${index + 1}`);
        const isMinor = card.querySelector('[data-companion-field="IsMinor"]').checked;
        card.querySelector('[data-companion-age]').hidden = !isMinor;
        card.querySelectorAll('[data-companion-field]').forEach(field => {
          const property = field.dataset.companionField;
          field.name = `Companions[${index}].${property}`;
          field.id = `companion-${index}-${suffixes[property]}`;
          field.disabled = !showDetails || (property === 'Age' && !isMinor);
          field.required = showDetails && (property === 'Name' || (property === 'Age' && isMinor));
        });
        card.querySelectorAll('[data-companion-label]').forEach(label => {
          label.htmlFor = `companion-${index}-${suffixes[label.dataset.companionLabel]}`;
        });
      });
      add.disabled = !showDetails || people.length >= 9;
      add.textContent = people.length >= 9 ? 'Máximo de 10 personas en total' : '+ Agregar otra persona';
      const count = showDetails ? people.length + 1 : 1;
      total.textContent = `${count} ${count === 1 ? 'persona en total' : 'personas en total'}, incluyéndote.`;
      submit.textContent = attending.value === 'true'
        ? `Confirmar para ${count} ${count === 1 ? 'persona' : 'personas'}` : 'Enviar mi respuesta';
    };

    companionForm.addEventListener('change', event => {
      if (event.target.name === 'HasCompanions' && hasCompanions() && cards().length === 0) appendCard();
      updateCompanions();
    });
    add.addEventListener('click', () => {
      if (cards().length >= 9) return;
      appendCard(); updateCompanions();
      cards().at(-1).querySelector('[data-companion-field="Name"]').focus();
    });
    list.addEventListener('click', event => {
      const remove = event.target.closest('[data-remove-companion]');
      if (!remove) return;
      remove.closest('[data-companion-card]').remove();
      if (cards().length === 0) choices.find(choice => choice.value === 'false').checked = true;
      updateCompanions();
      if (hasCompanions()) add.focus(); else choices.find(choice => choice.value === 'false').focus();
    });
    if (hasCompanions() && cards().length === 0) appendCard();
    updateCompanions();
  }

})();
