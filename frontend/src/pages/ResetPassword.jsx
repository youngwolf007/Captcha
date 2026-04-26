import { useState, useCallback, useRef } from 'react'
import './ResetPassword.css'

const INITIAL_FORM = { email: '', newPassword: '', confirmPassword: '', captchaInput: '' }

// Simple email format check — avoids loading captcha for clearly invalid input
const isValidEmail = email => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)

export default function ResetPassword() {
  const [form, setForm] = useState(INITIAL_FORM)
  const [captcha, setCaptcha] = useState(null)
  const [captchaLoading, setCaptchaLoading] = useState(false)
  const [status, setStatus] = useState(null)
  const [submitting, setSubmitting] = useState(false)
  const [showPassword, setShowPassword] = useState(false)
  // Track which email the current captcha was generated for
  const captchaEmailRef = useRef('')

  const loadCaptcha = useCallback(async (email) => {
    if (!isValidEmail(email)) return
    setCaptchaLoading(true)
    setCaptcha(null)
    captchaEmailRef.current = email
    try {
      const res = await fetch(`/api/captcha?email=${encodeURIComponent(email)}`)
      if (!res.ok) throw new Error()
      const data = await res.json()
      if (data.dntCaptchaImgUrl) {
        data.dntCaptchaImgUrl = data.dntCaptchaImgUrl.replace(/^https?:\/\/[^/]+/, '')
      }
      setCaptcha(data)
      setForm(f => ({ ...f, captchaInput: '' }))
    } catch {
      setStatus({ type: 'error', message: 'Failed to load captcha. Is the backend running?' })
    } finally {
      setCaptchaLoading(false)
    }
  }, [])

  const handleChange = e => {
    const { name, value } = e.target
    setForm(f => ({ ...f, [name]: value }))
    if (status?.type === 'error') setStatus(null)
  }

  // Load (or reload) captcha when the email field loses focus with a valid email.
  // Also reloads if the email changed since the last captcha was generated.
  const handleEmailBlur = e => {
    const email = e.target.value.trim()
    if (isValidEmail(email) && email !== captchaEmailRef.current) {
      loadCaptcha(email)
    }
  }

  const handleRefresh = () => loadCaptcha(form.email.trim())

  const handleSubmit = async e => {
    e.preventDefault()

    if (form.newPassword !== form.confirmPassword) {
      setStatus({ type: 'error', message: 'Passwords do not match.' })
      return
    }
    if (form.newPassword.length < 8) {
      setStatus({ type: 'error', message: 'Password must be at least 8 characters.' })
      return
    }
    if (!captcha) {
      setStatus({ type: 'error', message: 'Captcha not loaded. Please enter your email first.' })
      return
    }

    setSubmitting(true)
    setStatus(null)

    try {
      const params = new URLSearchParams({
        DNTCaptchaInputName: 'DNTCaptchaText',
        DNTCaptchaText: form.captchaInput,
        DNTCaptchaToken: captcha.dntCaptchaTokenValue ?? ''
      })

      const res = await fetch(`/api/auth/reset-password?${params}`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          email: form.email,
          newPassword: form.newPassword,
          confirmPassword: form.confirmPassword
        })
      })

      const data = await res.json()

      if (res.ok && data.success) {
        setStatus({ type: 'success', message: data.message })
        setForm(INITIAL_FORM)
        setCaptcha(null)
        captchaEmailRef.current = ''
      } else {
        setStatus({ type: 'error', message: data.message || 'Something went wrong.' })
        // Always refresh captcha after a failed attempt
        loadCaptcha(form.email.trim())
      }
    } catch {
      setStatus({ type: 'error', message: 'Network error. Please try again.' })
      loadCaptcha(form.email.trim())
    } finally {
      setSubmitting(false)
    }
  }

  const passwordMismatch =
    form.confirmPassword.length > 0 && form.newPassword !== form.confirmPassword

  const captchaReady = !captchaLoading && captcha
  const emailMissing = !isValidEmail(form.email)

  return (
    <div className="rp-wrapper">
      <div className="rp-card">
        <div className="rp-header">
          <div className="rp-icon">🔐</div>
          <h1>Reset Password</h1>
          <p>Enter your email and choose a new password.</p>
        </div>

        {status && (
          <div className={`rp-alert rp-alert--${status.type}`}>
            {status.type === 'success' ? '✓' : '✕'} {status.message}
          </div>
        )}

        <form onSubmit={handleSubmit} noValidate>
          <div className="rp-field">
            <label htmlFor="email">Email address</label>
            <input
              id="email"
              name="email"
              type="email"
              value={form.email}
              onChange={handleChange}
              onBlur={handleEmailBlur}
              placeholder="you@example.com"
              required
              autoComplete="email"
            />
          </div>

          <div className="rp-field">
            <label htmlFor="newPassword">New password</label>
            <div className="rp-input-wrap">
              <input
                id="newPassword"
                name="newPassword"
                type={showPassword ? 'text' : 'password'}
                value={form.newPassword}
                onChange={handleChange}
                placeholder="Min. 8 characters"
                required
                minLength={8}
                autoComplete="new-password"
              />
              <button
                type="button"
                className="rp-toggle-pw"
                onClick={() => setShowPassword(s => !s)}
                tabIndex={-1}
              >
                {showPassword ? '🙈' : '👁'}
              </button>
            </div>
          </div>

          <div className={`rp-field ${passwordMismatch ? 'rp-field--error' : ''}`}>
            <label htmlFor="confirmPassword">Confirm password</label>
            <div className="rp-input-wrap">
              <input
                id="confirmPassword"
                name="confirmPassword"
                type={showPassword ? 'text' : 'password'}
                value={form.confirmPassword}
                onChange={handleChange}
                placeholder="Repeat password"
                required
                autoComplete="new-password"
              />
            </div>
            {passwordMismatch && (
              <span className="rp-hint">Passwords do not match</span>
            )}
          </div>

          <div className="rp-field rp-captcha-field">
            <label>Captcha verification</label>
            <div className="rp-captcha-row">
              {emailMissing ? (
                <div className="rp-captcha-placeholder">Enter your email above to load captcha</div>
              ) : captchaLoading ? (
                <div className="rp-captcha-placeholder">Loading captcha…</div>
              ) : captcha?.dntCaptchaImgUrl ? (
                <img
                  src={captcha.dntCaptchaImgUrl}
                  alt="Captcha challenge"
                  className="rp-captcha-img"
                />
              ) : (
                <div className="rp-captcha-placeholder rp-captcha-placeholder--error">
                  Failed to load
                </div>
              )}
              <button
                type="button"
                className="rp-refresh-btn"
                onClick={handleRefresh}
                disabled={captchaLoading || emailMissing}
                title="Refresh captcha"
              >
                ↻
              </button>
            </div>
            <input
              name="captchaInput"
              type="text"
              value={form.captchaInput}
              onChange={handleChange}
              placeholder={emailMissing ? 'Enter email first' : 'Enter the answer above'}
              required
              autoComplete="off"
              inputMode="numeric"
              disabled={!captchaReady}
            />
          </div>

          <button
            type="submit"
            className="rp-submit-btn"
            disabled={submitting || captchaLoading || !captchaReady}
          >
            {submitting ? (
              <><span className="rp-spinner" /> Resetting…</>
            ) : (
              'Reset Password'
            )}
          </button>
        </form>

        <p className="rp-hint-bottom">
          Test accounts: <code>alice@example.com</code>, <code>bob@example.com</code>,{' '}
          <code>demo@example.com</code>
        </p>
      </div>
    </div>
  )
}
