/* Breed suggestions that follow the chosen species. Free text is still allowed. */
(function () {
  'use strict';
  var species = document.getElementById('Species');
  var list = document.getElementById('breedList');
  if (!species || !list) return;
  var breeds = {
    Dog: ['Mixed breed', 'Baladi', 'German Shepherd', 'Labrador Retriever', 'Golden Retriever', 'Husky', 'Poodle', 'Bulldog', 'Rottweiler', 'Beagle', 'Pomeranian', 'Chihuahua', 'Shih Tzu', 'Cocker Spaniel', 'Pug'],
    Cat: ['Mixed breed', 'Baladi', 'Persian', 'Siamese', 'British Shorthair', 'Maine Coon', 'Scottish Fold', 'Ragdoll', 'Bengal', 'Sphynx', 'Himalayan', 'Turkish Angora']
  };
  function fill() {
    list.innerHTML = '';
    (breeds[species.value] || []).forEach(function (b) { var o = document.createElement('option'); o.value = b; list.appendChild(o); });
  }
  species.addEventListener('change', fill);
  fill();
})();
