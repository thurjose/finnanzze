import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { i18n } from '@/i18n'
import { mockApi, renderWithApi } from '@/test/api'
import { BillImportPanel } from './BillImportPanel'

const url = '/api/credit-cards/card-1/bill-import'
const lines = [
  {
    line: {
      date: '2026-12-13',
      description: 'PADARIA CENTRAL',
      amount: -18.5,
      installmentNumber: null,
      installmentCount: null,
    },
    isForeign: false,
    status: 'manual',
    matchedTransactionId: 'tx-1',
  },
  {
    line: {
      date: '2026-12-07',
      description: 'LOJA ONLINE',
      amount: -100,
      installmentNumber: 2,
      installmentCount: 3,
    },
    isForeign: false,
    status: 'installment',
    matchedTransactionId: 'tx-2',
  },
  {
    line: {
      date: '2026-12-05',
      description: 'ESTORNO LOJA',
      amount: 10,
      installmentNumber: null,
      installmentCount: null,
    },
    isForeign: true,
    status: 'new',
    matchedTransactionId: null,
  },
]
const preview = { dueDate: '2027-01-10', total: 108.5, lines }

beforeEach(() => i18n.changeLanguage('pt'))
afterEach(() => vi.unstubAllGlobals())

function render() {
  renderWithApi(
    <BillImportPanel accountId="card-1" currency="BRL" onClose={() => {}} />,
  )
}

async function readPdf() {
  const file = new File(['%PDF-1.7'], 'fatura.pdf', { type: 'application/pdf' })
  await userEvent.upload(screen.getByLabelText('PDF da fatura'), file)
  await userEvent.click(screen.getByRole('button', { name: 'Ler fatura' }))
}

test('shows what each line becomes and the sum to compare', async () => {
  mockApi({ [`POST ${url}/preview`]: [200, preview] })
  render()

  await readPdf()

  expect(await screen.findByText('Vence em 10/01/2027')).toBeInTheDocument()
  expect(screen.getByText(/R\$\s108,50/)).toBeInTheDocument()
  const summary = screen.getByRole('list', { name: 'Resumo da leitura' })
  expect(within(summary).getByText('1 nova')).toBeInTheDocument()
  expect(
    within(summary).getByText('1 casa com um lançamento seu'),
  ).toBeInTheDocument()
  expect(screen.getByText('LOJA ONLINE (2/3)')).toBeInTheDocument()
  expect(screen.getByText(/em dólar/)).toBeInTheDocument()
})

test('confirms sending back the lines as they came, and shows what was saved', async () => {
  const sent = mockApi({
    [`POST ${url}/preview`]: [200, preview],
    [`POST ${url}`]: [200, { created: 1, merged: 1, confirmed: 1, skipped: 0 }],
  })
  render()
  await readPdf()

  await userEvent.click(
    await screen.findByRole('button', { name: 'Importar 3 linhas' }),
  )

  expect(await screen.findByRole('status')).toHaveTextContent(
    'Pronto: 1 novas, 1 juntadas com lançamentos seus, 1 parcelas confirmadas e 0 já importadas antes.',
  )
  expect(sent.at(-1)).toEqual({
    path: url,
    body: { lines: lines.map(({ line }) => line) },
  })
})

test('asks for the password when the PDF has one', async () => {
  mockApi({
    [`POST ${url}/preview`]: [
      400,
      { code: 'bill_import.password_required', traceId: 't' },
    ],
  })
  render()

  await readPdf()

  expect(await screen.findByRole('alert')).toHaveTextContent(
    'Este PDF tem senha.',
  )
  expect(screen.getByLabelText('Senha do PDF (se tiver)')).toHaveAttribute(
    'aria-invalid',
    'true',
  )
})

test('lets nothing be imported when every line came before', async () => {
  mockApi({
    [`POST ${url}/preview`]: [
      200,
      {
        ...preview,
        lines: lines.map((line) => ({ ...line, status: 'imported' })),
      },
    ],
  })
  render()

  await readPdf()

  await waitFor(() =>
    expect(
      screen.getByRole('button', { name: 'Nada novo para importar' }),
    ).toBeDisabled(),
  )
})
