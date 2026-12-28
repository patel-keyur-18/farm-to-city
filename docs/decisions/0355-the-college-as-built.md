# 0355. US-348 the college as built

- **Date:** 2026-12-28
- **Status:** Accepted with the story (the owner approved Preview 80 before the code)
- **Related:** ADR 0341 (§5 the district builds for a share), 0296 and 0298 (scholarships), 0338 (big repairs), 0352 (the solar park, the pattern this follows); spec 049 §3.1, §3.2 and §3.9

## As built

1. **An ordinary work of the treasury** on two acres beside the highway, (21, 19) and (22, 19): 40% of 8,00,000, 96 hours, by town money, a gift, a loan, a bond or the regional grant. An older save takes the ground by itself.
2. **Who goes** is settled at each close, after the secondary school's pupils: those who finish first, then up to 15 new ones within the 60 places, the best marks first. "Ready" counts people at the age they will have then.
3. **A family can spare somebody** when its season's income without them still covers its food and rent. Its budget is set again when they start or finish; savings drawn for food a moment earlier are put back first, so food is never paid for twice.
4. **A student** lives at home, earns nothing, takes no job or labouring, doesn't marry, and isn't counted among the working-age adults in the family's job need or *Jobs in town*.
5. **A graduate** is education level 4 with a trade. One rule, `ScholarshipRules.Trade`, answers for a returned scholar and a graduate alike, so a teacher, an engineer and a doctor do the same in your businesses and ask the same pay, whoever they are. A graduate belongs to nobody.
6. **The scholarships end** when it opens: offers still waiting are withdrawn with a message, none is offered again, and a student you pay for finishes as promised.
7. **Closed or worn:** with Education under half paid nobody starts and the season doesn't count for its students. With its big repair unpaid it has 45, then 30 places; nobody is sent home.
8. **On screen** (Preview 80): the page before, during and after building, 20 students at a time, the hiring board's note, a student's own page, a line in an acre's land value, a Codex card *A college of its own*, a Chronicle line.
9. **Save schema 44.** The slots a save holds for enlarging are now a fixed 18: they followed the number of buildings, so adding one would have broken every schema 43 save.

## Measured

| | Result |
| --- | --- |
| 1,500 people, a developing mayor who builds the college and the solar park (8 seeds) | median day 395, 381 to 414 (389 before the college) |
| The 1,253-person test town, six seasons after opening | 60 students, 28 graduates, 14 of them engineers; happiness 74 (75 before) |
| Pictures | three, 4.2 computed MB of the 40 set aside for the gate's buildings |
