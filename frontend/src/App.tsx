import { useEffect, useState } from 'react'
import './App.css'

// Same shape as the JSON from GET /api/lines
type LineSummary = {
  line: string
  records: number
  avgDelayMinutes: number
}

function App() {
  const [lines, setLines] = useState<LineSummary[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  // Runs once, when the page first loads
  useEffect(() => {
    fetch('/api/lines')
      .then((response) => {
        if (!response.ok) throw new Error(`API returned ${response.status}`)
        return response.json()
      })
      .then((data: LineSummary[]) => setLines(data))
      .catch((err: Error) => setError(err.message))
      .finally(() => setLoading(false))
  }, [])

  return (
    <main>
      <h1>Bergen delays</h1>
      <p>Average delay per line, from the data the Collector has gathered.</p>

      {loading && <p>Loading…</p>}
      {error && <p className="error">Could not load lines: {error}. Is the API running?</p>}

      {!loading && !error && (
        <table>
          <thead>
            <tr>
              <th>Line</th>
              <th>Records</th>
              <th>Avg. delay (min)</th>
            </tr>
          </thead>
          <tbody>
            {lines.map((l) => (
              <tr key={l.line}>
                <td>{l.line.replace('SKY:Line:', '')}</td>
                <td>{l.records}</td>
                <td>{l.avgDelayMinutes.toFixed(1)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </main>
  )
}

export default App
