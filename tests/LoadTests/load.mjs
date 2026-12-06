// Dependency-free load generator for ERP.WebHost (Node 18+). Usage:
//   node tests/LoadTests/load.mjs <baseUrl> <jwtSecret> [durationSec=15] [concurrency=50]
// Mints test JWTs locally (needs the host's Jwt:SigningKey) - run against a disposable environment only.
import crypto from 'node:crypto'

const [base = 'http://localhost:5181', secret, durArg = '15', concArg = '50'] = process.argv.slice(2)
if (!secret) { console.error('usage: node load.mjs <baseUrl> <jwtSecret> [durationSec] [concurrency]'); process.exit(1) }
const DURATION = Number(durArg) * 1000, CONC = Number(concArg)

const b64 = (b) => Buffer.from(b).toString('base64url')
function mint(tenant, company, perms) {
  const now = Math.floor(Date.now() / 1000)
  const h = b64(JSON.stringify({ alg: 'HS256', typ: 'JWT' }))
  const p = b64(JSON.stringify({
    'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier': crypto.randomUUID(),
    'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name': 'load', tenant_id: tenant, company_id: company,
    permission: perms, jti: crypto.randomUUID(), nbf: now, exp: now + 3600, iss: 'ERP.Factory', aud: 'ERP.Factory.Clients' }))
  const s = crypto.createHmac('sha256', secret).update(`${h}.${p}`).digest('base64url')
  return `${h}.${p}.${s}`
}
const tenant = crypto.randomUUID(), company = crypto.randomUUID()
const token = mint(tenant, company, ['Customer.Read', 'Customer.Create'])
const auth = { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' }

async function scenario(name, makeReq) {
  const lat = []; let ok = 0, err = 0, rate = 0; const codes = {}
  const end = Date.now() + DURATION
  const worker = async () => {
    while (Date.now() < end) {
      const [url, init] = makeReq()
      const t0 = performance.now()
      try {
        const r = await fetch(base + url, init); await r.arrayBuffer()
        lat.push(performance.now() - t0); codes[r.status] = (codes[r.status] || 0) + 1
        if (r.status < 400) ok++; else if (r.status === 429) rate++; else err++
      } catch { err++ }
    }
  }
  const t0 = Date.now(); await Promise.all(Array.from({ length: CONC }, worker)); const secs = (Date.now() - t0) / 1000
  lat.sort((a, b) => a - b); const q = (p) => lat.length ? lat[Math.min(lat.length - 1, Math.floor(lat.length * p))].toFixed(1) : '-'
  console.log(`${name.padEnd(28)} rps=${(lat.length / secs).toFixed(0).padStart(6)}  p50=${q(0.5).padStart(7)}ms p95=${q(0.95).padStart(7)}ms p99=${q(0.99).padStart(7)}ms  ok=${ok} err=${err} 429=${rate} codes=${JSON.stringify(codes)}`)
}

let seq = 0
const run = crypto.randomBytes(3).toString('hex')
await scenario('GET /health/live', () => ['/health/live', {}])
await scenario('POST customer (write)', () => ['/api/v1/master/customers', { method: 'POST', headers: auth,
  body: JSON.stringify({ code: `L${run}-${seq++}`, name: 'Load Customer', type: 1, category: 1 }) }])
await scenario('GET customers?page=1 (read)', () => ['/api/v1/master/customers?pageNumber=1&pageSize=20', { headers: auth }])
await scenario('GET customers?search (read)', () => ['/api/v1/master/customers?pageNumber=1&pageSize=20&search=Load', { headers: auth }])
await scenario('GET unauthenticated (401)', () => ['/api/v1/master/customers', {}])
