function crearFormulario() {
  var f = FormApp.create('Tekken Univalle: tu opinión');
  f.setDescription('Cuéntanos qué te pareció el juego. Toma un minuto.');
  f.setConfirmationMessage('¡Gracias! Tu opinión quedó guardada.');

  f.addScaleItem().setTitle('¿Te gustó el juego?').setBounds(1, 5).setLabels('Nada', '¡Brutal!').setRequired(true);
  f.addMultipleChoiceItem().setTitle('Tu peleador favorito')
    .setChoiceValues(['Erick', 'German Rico', 'Ing. Guido Pérez', 'Don Ramón']);
  f.addMultipleChoiceItem().setTitle('Tu mapa favorito')
    .setChoiceValues(['Informática', 'Tecnología', 'Entrada', 'Navidad']);
  f.addTextItem().setTitle('¿Qué inges quieres que metamos?');
  f.addCheckboxItem().setTitle('¿Qué mejorarías?')
    .setChoiceValues(['Golpes y movimientos', 'Parecido de los peleadores', 'Gráficos', 'Música y voces',
      'Controles', 'Más mapas', 'Más peleadores', 'Que corra más fluido']);
  f.addParagraphTextItem().setTitle('Tus sugerencias');
  f.addTextItem().setTitle('Tu nombre (opcional)');

  Logger.log('ENVÍA ESTE LINK A LA GENTE: ' + f.getPublishedUrl());
  Logger.log('AQUÍ VES LAS RESPUESTAS: ' + f.getEditUrl() + '#responses');
}
