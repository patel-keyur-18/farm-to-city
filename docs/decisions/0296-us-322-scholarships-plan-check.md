# 0296. US-322 plan check: scholarships are for every family in the town, and each subject changes something

- Date: 2026-12-23
- Status: Accepted (the owner, 2026-12-23)
- Deciders: the owner (five gaps); Claude (the small calls, shown to the owner)
- Related: spec 043 §3.7, ADR 0226, ADR 0239 (G14), ADR 0262; pay amended by ADR 0298

## Context

Spec 043 §3.7 offers a scholarship to 18-year-old secondary graduates of your own households, and names what each subject becomes. Checked against the code: almost nobody would ever be offered (own tenants alone give one graduate every 4 to 8 seasons), and three of the four subjects changed nothing or had no job to take.

## Decisions

1. **Every family in the town** (the old village stays out: it has no individual people). Builders' families are real people with names and school records, so G14's claim was wrong.
2. **A sponsored teacher takes your tuition centre's tutor post**, at a hired tutor's wage. Each child gains 2 points of farming and crafting a season instead of 1 (the cap of 10 seasons of tuition stays). The district already posts and pays every school teacher, so a district post would have changed nothing.
3. **A sponsored engineer is your construction firm's foreman only**, at 40% more wage; the firm gets 10% more mason-days from the next season. The food plant is almost never full (15 t a day against about 6 t from the valley), so 10% more output there would buy nothing.
4. **When a graduate returns and the post is taken, a card asks.** *Give the job* lets the holder go (worker or manager), or stops you running it. *Not now* leaves them waiting on the hiring board for 2 closes.
5. **A sponsored doctor is trusted by the town:** at your private clinic the share of visits that come to you rises by 10 points (5 in 10 to 6 in 10 at the usual fee). The wage is a hired doctor's.

## Small calls

- Scholarships open with the Town.
- Teacher, engineer and doctor are offered only while you own that business, one student or bonded professional for each at a time. A nurse needs only the public clinic.
- A nurse adds 100 places to the public clinic (it matters once the clinic is full) and earns 20,000 a season from the district.
- A graduate returns with a crafting skill of at least 50, so a trained professional is never worse than a hired one.
- While studying, a student is not a resident and the family earns less.
- The card's marks are the graduate's crafting skill; the two with the highest marks are offered. An unanswered card lapses at the next close.
- Your own family's children are not offered (you manage their work already, spec 035).
