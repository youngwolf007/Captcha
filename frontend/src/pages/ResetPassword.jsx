import { useState, useCallback, useRef } from 'react'
import './ResetPassword.css'

const INITIAL_FORM = { email: '', newPassword: '', confirmPassword: '', captchaInput: '' }

const isValidEmail = email => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)

// Must match CaptchaInput.BuildContext() on the backend:
// {prop_lower}={value_lower}:... sorted alphabetically by prop name
function buildContext(fields) {
  return Object.entries(fields)
    .sort(([a], [b]) => a.localeCompare(b))
    .map(([k, v]) => `${k}=${(v ?? '').toLowerCase()}`)
    .join(':')
}

export default function ResetPassword() {
  const [form, setForm] = useState(INITIAL_FORM)
  const [captcha, setCaptcha] = useState(null)
  const [captchaLoading, setCaptchaLoading] = useState(false)
  const [status, setStatus] = useState(null)
  const [submitting, setSubmitting] = useState(false)
  const [showPassword, setShowPassword] = useState(false)
  const captchaContextRef = useRef('')

  const loadCaptcha = useCallback(async (email, newPassword, confirmPassword) => {
    if (!isValidEmail(email) || !newPassword || !confirmPassword) return

    const context = buildContext({
      confirmpassword: confirmPassword,
      email,
      newpassword: newPassword
    })

    // Skip reload if context hasn't changed
    if (context === captchaContextRef.current) return

    setCaptchaLoading(true)
    setCaptcha(null)
    captchaContextRef.current = context
    try {
      const res = await fetch('/api/captcha', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ context })
      })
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

  // Reload captcha whenever any main field loses focus, once all three are filled
  const handleFieldBlur = () => {
    const { email, newPassword, confirmPassword } = form
    loadCaptcha(email.trim(), newPassword, confirmPassword)
  }

  const handleRefresh = () => {
    captchaContextRef.current = ''
    loadCaptcha(form.email.trim(), form.newPassword, form.confirmPassword)
  }

  const handleSubmit = async e => {
    e.preventDefault()
    debugger;
    if (form.newPassword !== form.confirmPassword) {
      setStatus({ type: 'error', message: 'Passwords do not match.' })
      return
    }
    if (form.newPassword.length < 8) {
      setStatus({ type: 'error', message: 'Password must be at least 8 characters.' })
      return
    }
    if (!captcha) {
      setStatus({ type: 'error', message: 'Captcha not loaded. Please fill all fields first.' })
      return
    }

    setSubmitting(true)
    setStatus(null)

    try {
      const res = await fetch('/api/auth/reset-password', {
        method: 'POST',
        headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
        body: new URLSearchParams({
          email: form.email,
          newPassword: form.newPassword,
          confirmPassword: form.confirmPassword,
          DNTCaptchaToken: captcha.dntCaptchaTokenValue ?? '',
          DNTCaptchaText: captcha.dntCaptchaTextValue ?? '',
          DNTCaptchaInputText: form.captchaInput,
        })
      })

      const data = await res.json()

      if (res.ok && data.success) {
        setStatus({ type: 'success', message: data.message })
        setForm(INITIAL_FORM)
        setCaptcha(null)
        captchaContextRef.current = ''
      } else {
        setStatus({ type: 'error', message: data.message || 'Something went wrong.' })
        captchaContextRef.current = ''
        loadCaptcha(form.email.trim(), form.newPassword, form.confirmPassword)
      }
    } catch {
      setStatus({ type: 'error', message: 'Network error. Please try again.' })
      captchaContextRef.current = ''
      loadCaptcha(form.email.trim(), form.newPassword, form.confirmPassword)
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
              onBlur={handleFieldBlur}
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
                onBlur={handleFieldBlur}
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
                onBlur={handleFieldBlur}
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
                  Fill all fields above to load captcha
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
