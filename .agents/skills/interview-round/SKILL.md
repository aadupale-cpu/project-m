---
name: interview-round
description: Runs one story-interview round with the user (multiple-choice questions, a scenario probe, a canon card, lock/edit/park) and updates the Story Bible. Use when a phase calls for an interview, when a story decision is missing, or when the user types /interview-round.
---

# Interview round

Input: a round number. Default is the next unfinished round in docs/INTERVIEW_LOG.md.

1. Read docs/STORY_BIBLE.md, docs/INTERVIEW_LOG.md, the round's section in docs/INTERVIEW_BANK.md, and any research/ notes tagged for this round.
2. Adapt the questions. Drop anything already answered. Rewrite options so they fit the canon so far. Max 5 numbered questions; one must be a scenario probe (from the bank or invented), and the others are direct questions.
3. Send ONE message in this format:

   ROUND n: Title (5 questions, about 3 minutes)
   Inspiration cards: up to 3 items from research/, each 2 lines or fewer, paraphrased, with the note number.
   For each question:
   Rn-Qk. Question text
   A) ...  B) ...  C) ...  D) ...  E) Surprise me  F) Other: ___
   Why it matters: one line on the gameplay or story effect.
   For the probe: a 2 to 3 line situation, 3 or 4 reactions, and one line on what each reaction would imply.
   Close with: Reply like "1B 2A 3E 4F:custom text 5C".

4. When the user replies, restate their choices as a Canon Card (12 lines or fewer). For each probe, state what the reaction implies for tone, theme, or character. Ask: Lock, Edit, or Park.
   - "Surprise me": decide, tag [AGENT-CHOICE], include it in the card.
   - Park: add to Open Questions with the round to revisit.
5. On Lock: update the matching Story Bible sections, bump canonVersion, append the card to docs/INTERVIEW_LOG.md, then run /story-compile for the affected areas.
6. If the user asks to keep something secret, store it in docs/SECRET_CANON.md and refer to it only as [SECRET-n] in chat.
7. Never start the next round in the same message. End with the next round's name and what gets built meanwhile.
