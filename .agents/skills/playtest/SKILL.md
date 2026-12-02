---
name: playtest
description: Plays the running build (with a browser tool if available) and reports bugs, friction, and feel issues with evidence. Use after a phase build, before a phase report, or when the user types /playtest.
---

# Playtest

1. Start the dev server or a preview build. Open it with the browser tool if you have one; otherwise run the Playwright suite and describe the results.
2. Follow the current phase's playtest script in docs/BUILD_PLAN.md.
3. Test at 1280x720 and at 390x844, in landscape and portrait.
4. For each issue record severity (blocker, major, minor), steps, expected versus actual, and a screenshot if available. Fix blockers and majors now. List minors.
5. Add a regression test for each fixed bug.
6. Report in 20 lines or fewer: what works, what was fixed, what remains.
