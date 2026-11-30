// Place order on the checkout page (CAR-93). After the first click the button turns off and says
// "Placing order…", so a double click can't send the order twice and hold double the stock.
//
// Markup it looks for:
//   <form data-place-order> ... <button type="submit">Place order</button> </form>
(function () {
  var forms = document.querySelectorAll('form[data-place-order]');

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
      button.textContent = 'Placing order…';
    });
  });
})();
