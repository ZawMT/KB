import { useEffect, useState } from 'react'

type JobApplication = {
  id: number
  company: string
  role: string
  appliedOn: string
}

const API = 'http://localhost:5199'

export default function App() {
  const [jobs, setJobs] = useState<JobApplication[]>([])

  useEffect(() => {
    fetch(`${API}/applications`)
      .then(res => res.json())
      .then(setJobs)
  }, [])

  return (
    <main>
      <h1>My job applications</h1>
      <ul>
        {jobs.map(j => (
          <li key={j.id}>
            {j.company}, {j.role}, {new Date(j.appliedOn).toLocaleDateString()}
          </li>
        ))}
      </ul>
    </main>
  )
}