type TokenPanelProps = {
  token: string;
  onTokenChange: (value: string) => void;
  apiUrl: string;
};

export function TokenPanel({ token, onTokenChange, apiUrl }: TokenPanelProps) {
  return (
    <section className="panel p-6">
      <div className="mb-4 flex items-center justify-between gap-4">
        <div>
          <p className="font-display text-lg font-semibold text-ink">Connection</p>
          <p className="text-sm text-slate-600">
            The form will call <span className="font-semibold text-ink">{apiUrl}</span>
          </p>
        </div>
        <span className="rounded-full bg-canary/40 px-3 py-1 text-xs font-semibold uppercase tracking-[0.2em] text-ink">
          JWT demo
        </span>
      </div>

      <label className="label" htmlFor="jwt-token">
        Bearer token
      </label>
      <textarea
        id="jwt-token"
        rows={4}
        className="field resize-none"
        placeholder="Paste the Admin JWT used by POST /events"
        value={token}
        onChange={(event) => onTokenChange(event.target.value)}
      />
      <p className="mt-3 text-sm text-slate-600">
        The token is stored in localStorage so you can keep testing local Docker, local F5 and AWS
        modes without repasting it all the time.
      </p>
    </section>
  );
}

