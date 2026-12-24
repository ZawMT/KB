import { useEffect, useState } from 'react'

type JobApplication = { id: number; company: string; role: string; appliedOn: string }
type Mode = 'login' | 'register'

const API = 'http://localhost:5199'

export default function App() {
  const [jobs, setJobs] = useState<JobApplication[]>([])
  const [token, setToken] = useState<string | null>(null)
  const [mode, setMode] = useState<Mode>('login')
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [company, setCompany] = useState('')
  const [role, setRole] = useState('')
  const [error, setError] = useState('')
  const [info, setInfo] = useState('')
  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')

  async function loadJobs() {
    if (!token) { setJobs([]); return }
    const res = await fetch(`${API}/applications`, { headers: { Authorization: `Bearer ${token}` } })
    if (res.ok) setJobs(await res.json())
  }

  useEffect(() => { loadJobs() }, [token])

  function clearMessages() {
    setError('')
    setInfo('')
  }

  async function showProblem(res: Response, fallback: string) {
    try {
      const problem: { errors?: Record<string, string[]>; message?: string } = await res.json()
      const messages = Object.values(problem.errors ?? {}).flat()
      setError(messages.length ? messages.join(' ') : problem.message ?? fallback)
    } catch {
      setError(fallback)
    }
  }

  async function login() {
    clearMessages()
    const res = await fetch(`${API}/login`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ username, password }),
    })
    if (!res.ok) { setError('Wrong username or password'); return }
    const data: { token: string } = await res.json()
    setToken(data.token)
    setPassword('')
  }

  async function register() {
    clearMessages()
    const res = await fetch(`${API}/register`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ username, password }),
    })
    if (!res.ok) { await showProblem(res, 'Could not register'); return }
    await login()
  }

  async function resetPassword() {
    clearMessages()
    if (!username) { setError('Type your username first'); return }
    await fetch(`${API}/reset-password`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ username }),
    })
    setInfo('If that user exists, the password is now the default one.')
  }

  async function save() {
    clearMessages()
    const res = await fetch(`${API}/applications`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
      body: JSON.stringify({ company, role, appliedOn: new Date().toISOString() }),
    })
    if (res.status === 401) { setToken(null); setError('Please log in again'); return }
    if (!res.ok) { await showProblem(res, 'Check the company and role'); return }
    setCompany('')
    setRole('')
    await loadJobs()
  }

  async function changePassword() {
    clearMessages()
    const res = await fetch(`${API}/change-password`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
      body: JSON.stringify({ currentPassword, newPassword }),
    })
    if (res.status === 401) { setToken(null); setError('Please log in again'); return }
    if (!res.ok) { await showProblem(res, 'Could not change the password'); return }
    setCurrentPassword('')
    setNewPassword('')
    setInfo('Password changed.')
  }

  function logout() {
    setToken(null)
    setUsername('')
    clearMessages()
  }

  return (
    <main>
      <h1>My job applications</h1>
      {error && <p style={{ color: 'crimson' }}>{error}</p>}
      {info && <p style={{ color: 'seagreen' }}>{info}</p>}

      {token ? (
        <>
          <p>Logged in as {username}</p>
          <form onSubmit={e => { e.preventDefault(); save() }}>
            <input placeholder="Company" value={company} onChange={e => setCompany(e.target.value)} />
            <input placeholder="Role" value={role} onChange={e => setRole(e.target.value)} />
            <button>Add</button>
            <button type="button" onClick={logout}>Log out</button>
          </form>
          <h2>Change password</h2>
          <form onSubmit={e => { e.preventDefault(); changePassword() }}>
            <input type="password" placeholder="Current password" value={currentPassword} onChange={e => setCurrentPassword(e.target.value)} />
            <input type="password" placeholder="New password" value={newPassword} onChange={e => setNewPassword(e.target.value)} />
            <button>Change</button>
          </form>
          <ul>
            {jobs.map(j => (
              <li key={j.id}>{j.company}, {j.role}, {new Date(j.appliedOn).toLocaleDateString()}</li>
            ))}
          </ul>
        </>
      ) : (
        <form onSubmit={e => { e.preventDefault(); mode === 'login' ? login() : register() }}>
          <input placeholder="Username" value={username} onChange={e => setUsername(e.target.value)} />
          <input type="password" placeholder="Password" value={password} onChange={e => setPassword(e.target.value)} />
          <button>{mode === 'login' ? 'Log in' : 'Register'}</button>
          <button type="button" onClick={() => { clearMessages(); setMode(mode === 'login' ? 'register' : 'login') }}>
            {mode === 'login' ? 'New here? Register' : 'Have an account? Log in'}
          </button>
          {mode === 'login' && (
            <button type="button" onClick={resetPassword}>Forgot password</button>
          )}
        </form>
      )}
    </main>
  )
}
