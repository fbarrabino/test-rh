import { useId, useState, type InputHTMLAttributes } from 'react'

type Props = Omit<InputHTMLAttributes<HTMLInputElement>, 'id'> & {
  etiqueta: string
  error?: string
  ayuda?: string
  /** Agrega el botón Mostrar/Ocultar en campos de contraseña. */
  revelable?: boolean
}

export function Campo({ etiqueta, error, ayuda, revelable, type, ...input }: Props) {
  const id = useId()
  const [visible, setVisible] = useState(false)
  const idNota = `${id}-nota`
  const nota = error ?? ayuda

  return (
    <div className="campo">
      <label htmlFor={id}>{etiqueta}</label>
      <div className="campo-control">
        <input
          id={id}
          type={revelable && visible ? 'text' : type}
          aria-invalid={error ? true : undefined}
          aria-describedby={nota ? idNota : undefined}
          {...input}
        />
        {revelable && (
          <button
            type="button"
            className="campo-revelar"
            onClick={() => setVisible((v) => !v)}
            aria-label={visible ? 'Ocultar contraseña' : 'Mostrar contraseña'}
          >
            {visible ? 'Ocultar' : 'Mostrar'}
          </button>
        )}
      </div>
      {nota && (
        <p id={idNota} className={error ? 'campo-error' : 'campo-ayuda'}>
          {nota}
        </p>
      )}
    </div>
  )
}

export function AvisoError({ mensajes }: { mensajes: string[] }) {
  if (mensajes.length === 0) return null
  return (
    <div className="aviso-error" role="alert">
      {mensajes.length === 1 ? (
        <p>{mensajes[0]}</p>
      ) : (
        <ul>
          {mensajes.map((m) => (
            <li key={m}>{m}</li>
          ))}
        </ul>
      )}
    </div>
  )
}
