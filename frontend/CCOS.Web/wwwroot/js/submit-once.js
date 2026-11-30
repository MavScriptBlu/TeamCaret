// RSVP and Cancel RSVP on the event page (CAR-94). After the first click the button turns off and
// shows what it's doing, so a double click doesn't send the request twice. The API also handles
// two requests at once; this just saves the extra trip.
//
// Markup it looks for:
//   <form data-submit-once data-busy-text="Saving…"> ... <button type="submit">RSVP</button> </form>
(function () {
  var forms = document.querySelectorAll('form[data-submit-once]');

  forms.forEach(function (form) {
    form.addEventListener('submit', function (event) {
      var button = form.querySelector('button[type="submit"]');
      if (!button) return;

      if (form.dataset.submitted === 'true') {
        event.preventDefault();
        return;
      }

      form.dataset.submitted = 'true';
      button.disabled = true;
      button.setAttribute('aria-busy', 'true');
      if (form.dataset.busyText) {
        button.textContent = form.dataset.busyText;
      }
    });
  });
})();
