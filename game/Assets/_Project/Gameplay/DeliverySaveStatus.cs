using System;

namespace Game.Gameplay
{
    // One failed operation at a time. A skipped checkpoint never clears an error or starts a toast.
    internal sealed class DeliverySaveStatus
    {
        const float RetrySeconds = 10f, NoticeSeconds = 2f; // WORKING_VALUE
        public string Title { get; private set; }
        public string Note { get; private set; }
        public bool Pending => Title != null;
        public bool CanDefer { get; private set; }
        public bool Deferred { get; private set; }
        Action retry;
        float retryAt, hideAt;

        public void Fail(string title, Exception error, Action repeat, bool canDefer = false, string note = null)
        {
            Title = title;
            int code = error.HResult & 0xffff;
            Note = note ?? (code == 112 || code == 39
                ? "Zwolnij miejsce na dysku i spróbuj ponownie."
                : "Sprawdź wolne miejsce i dostęp do plików gry.");
            retry = repeat;
            CanDefer = canDefer;
            Deferred = false;
            hideAt = 0;
        }

        public void Later(float now)
        {
            if (!CanDefer) return;
            Deferred = true;
            retryAt = now + RetrySeconds;
        }

        public void Tick(float now)
        {
            if (!Deferred || now < retryAt) return;
            Retry();
            if (CanDefer) Later(now);
        }

        public void Retry()
        {
            var repeat = retry;
            Reset();
            repeat?.Invoke();
        }

        public void Reset()
        {
            Title = Note = null;
            retry = null;
            CanDefer = Deferred = false;
            hideAt = 0;
        }

        public void Written(float now)
        {
            Reset();
            hideAt = now + NoticeSeconds;
        }

        public string Notice(float now) => Deferred ? "Kurs niezapisany" : now < hideAt ? "Zapisano" : null;
    }
}
