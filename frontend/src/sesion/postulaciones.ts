export const ESTADOS_POSTULACION_SIGUIENTES: Record<string, string[]> = {
  Registrada: ['EnEvaluacion', 'Cerrada'],
  EnEvaluacion: ['Evaluada', 'Cerrada'],
  Evaluada: ['EnEntrevista', 'Cerrada'],
  EnEntrevista: ['Cerrada'],
  Cerrada: [],
}

export const ETIQUETAS_ESTADO_POSTULACION: Record<string, string> = {
  Registrada: 'Registrada',
  EnEvaluacion: 'En evaluación',
  Evaluada: 'Evaluada',
  EnEntrevista: 'En entrevista',
  Cerrada: 'Cerrada',
}
