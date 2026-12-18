import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { addProduct, getProducts } from '../../api/endpoints'
import { errorMessage } from '../../api/client'
import { ErrorMessage, Loading } from '../../components/Status'

export function ProductsPage() {
  const qc = useQueryClient()
  const products = useQuery({ queryKey: ['products'], queryFn: getProducts })
  const [name, setName] = useState('')
  const [formError, setFormError] = useState('')
  const add = useMutation({
    mutationFn: (productName: string) => addProduct(productName),
    onSuccess: () => {
      setName('')
      qc.invalidateQueries({ queryKey: ['products'] })
    },
    onError: (err) => setFormError(errorMessage(err)),
  })

  function handleSubmit(e: FormEvent) {
    e.preventDefault()
    setFormError('')
    if (!name.trim()) return setFormError('Escribe un nombre')
    add.mutate(name.trim())
  }

  return (
    <section>
      <div className="page-head">
        <div>
          <h1>Productos</h1>
          <p className="sub">
            Cada campaña promociona un producto. La landing pública se busca por el nombre del producto.
          </p>
        </div>
      </div>

      <form className="inline-form card" onSubmit={handleSubmit} noValidate>
        <div className="field">
          <label htmlFor="product-name">Nombre del producto</label>
          <input id="product-name" value={name} onChange={(e) => setName(e.target.value)} />
        </div>
        <button className="btn btn-primary" type="submit" disabled={add.isPending}>
          Añadir
        </button>
      </form>
      {formError && (
        <p className="alert alert-error" role="alert">
          {formError}
        </p>
      )}

      {products.isLoading ? (
        <Loading />
      ) : products.isError ? (
        <ErrorMessage error={products.error} onRetry={() => products.refetch()} />
      ) : products.data?.length ? (
        <table className="table">
          <thead>
            <tr>
              <th>Id</th>
              <th>Nombre</th>
              <th>Landing pública</th>
            </tr>
          </thead>
          <tbody>
            {products.data.map((p) => (
              <tr key={p.id ?? p.name}>
                <td>{p.id}</td>
                <td>{p.name}</td>
                <td>
                  <a href={`/l/${encodeURIComponent(p.name)}`} target="_blank" rel="noreferrer">
                    /l/{p.name}
                  </a>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      ) : (
        <div className="empty">
          <strong>Todavía no hay productos.</strong>Escribe el nombre arriba para crear el primero.
        </div>
      )}
    </section>
  )
}
