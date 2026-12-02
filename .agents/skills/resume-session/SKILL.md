---
name: resume-session
description: Reloads project context in a fresh chat and continues from the recorded state. Use at the start of any new conversation about this project or when the user types /resume-session.
---

# Resume session

1. Read docs/PROJECT_STATE.md, the last 20 lines of docs/DECISIONS.md, the last round in docs/INTERVIEW_LOG.md, and the headings and locked items of docs/STORY_BIBLE.md.
2. Run git status and git log -5 --oneline. If dependencies are installed, run npm run check.
3. Reply in 6 lines or fewer: where we are, what is playable, what is next, and any drift between docs and code.
4. Continue with the next step of the current phase unless the user redirects.
