# 048. Names

- Status: Approved (the owner, 2026-12-27; N1 and N2 closed the same day)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Citizens and workforce (identity), Player journey (the founder)
- Related ADRs: 0341 (§4: more first names, family names, no full name twice in a town), 0070 (a bride moves in, a daughter marries away), 0194 (English only), 0207 (the founder's name), 0213 to 0215 (the founder's family, given names)
- Depends on specs: 006 (hands and labourers), 014 (households, family trees), 015 (the hiring board), 034 (the founder's and the town's names), 035 (the founder's family)
- Stories: US-347 (names, 5, S53)

## 1. Goal

Everyone in the town has a name of their own, and a family you come to know by its name.

**Lesson:** none of its own; it makes every other story in the game about somebody.

## 2. Scope

**In:**
- 300 men's and 300 women's first names and 150 family names (§3.1, the annex).
- Who gets which name, and no full name twice in a town (§3.2).
- How a family name passes on (§3.3).
- Where the full name and where the first name shows (§3.4).
- People in towns that already exist (§3.5).
- The founder's own family name, chosen by the player (§3.7).

**Out:**
- Any effect on the game: a family name never touches a job, skill, wage, trait, price, vote or story (§3.6).
- Names for places, animals and businesses: as they are.
- Scripts other than Latin (ADR 0194).

## 3. Rules and formulas

### 3.1 The lists

Real names, in seven groups of naming custom, so that a family's names belong together (a Khan household has an Ayesha, not a Gurpreet).

| Group | Families | Men | Women | Family names |
| --- | --- | --- | --- | --- |
| Shared (north and centre) | 32% | 97 | 103 | 29 |
| West | 26% | 35 | 32 | 31 |
| South | 13% | 37 | 33 | 17 |
| East | 10% | 33 | 33 | 32 |
| Punjab | 6% | 30 | 18 | 16 |
| Muslim | 10% | 48 | 51 | 15 |
| Christian | 3% | 20 | 30 | 10 |

- The *Shared* first names are also used by West, South and East families. Punjab, Muslim and Christian families use their own list.
- The group is in the data only. The game never shows or names it.
- Every name is 2 to 12 letters (D'Souza has an apostrophe too), so a full name is at most 25 characters with its space.
- Today's 40 first names stay, with their ids.

### 3.2 Who gets which name

| Rule | Behaviour |
| --- | --- |
| A new family | The group by the shares above (a seeded roll), then the group's **least used family name** in the town; ties by a seeded roll |
| A new person | Of the first names the family's group may use, the **least used in the town** for that sex that no one of the same family name already has; ties by a seeded roll |
| In the town | Everyone who lives or works here: your people, builders' tenants, hands, labourers, people asking for work today, your businesses' workers and night workers, the watchman and the caretaker, and the founder's family |
| Man or woman first | Today some newcomers (people asking for work, neighbours, night workers, hands who move in) are a man or a woman because of the name drawn. Now that is rolled first, half and half, and the name follows |
| No full name twice | Two living people in the town never share first and family name. If a list ever runs out, the next least used family name is taken |
| Kept apart | A new full name is never the founder's, one of the game's characters' (a rival, an advisor, an investor), or one of the well-known people's on the list in the annex |
| The dead and the gone | Their names are free at once: a grandchild may be named after a grandfather, as families do |
| Exceptions | Names the player types (the founder, his wife, their children) are never refused for being taken |

**How often a first name comes back in the largest City (2,500 people):** about 4 people for each first name, in 4 different families.

### 3.3 Families

| Event | Family name |
| --- | --- |
| Birth | The father's (the mother's if there is no father) |
| A son's bride moves in (ADR 0070) | Takes her husband's |
| A daughter marries away | Takes her husband's in the family tree, drawn as for a new family |
| A son founds his own household | Keeps it |
| A single hand or labourer | Has his own from the day he comes; his family has it when they join him |
| If two would then share a full name (a bride, a birth) | A baby is given another first name; a bride keeps her own family name beside her husband's household |

### 3.4 Where which name shows

| Place | Shows | Example |
| --- | --- | --- |
| A person's card, the hiring board, lists of people, a letter's title, the Chronicle, stories, phone notes | the full name | Ramesh Patil |
| A family (a house, the People page, rent, a petition) | the family | The Patil family |
| Two families of one name on one page | the family and its head | The Patil family (Ramesh) |
| A family's own page and tree, whose title has the family name; your own family | the first name | Ramesh |
| Buttons, the map, one-line messages, a second mention in a text | the first name | Hire Ramesh |
| The Town page's ribbon | the mayor's first name and the town (two long names and a town's don't fit) | Mayor Sanjay · Kesarpur |

### 3.5 Towns that already exist

- Everyone keeps their first name (but see the last point) and gets a family name when the town is first opened: households in the order they came, related households sharing one (a son's his father's).
- The group is chosen among those the family's first names fit.
- If people of two families would share a full name, the later family takes the next family name.
- If two people of one family (or of related households) have the same first name, which happens today once a town has over 20 men or 20 women, **the younger one gets a new first name**, once, at that first opening. A name the player typed never changes: then the other one's does, whatever their ages (N2). The Chronicle and the stories keep a person's name with each entry, so the entries about them are changed with it (found by the person's id).
- The first names the player chose (the founder, his wife, their children) stay as they are; their family name is §3.7's.

### 3.6 Fair and careful

- In India most family names are read as a community, and many began as a caste's or an office's. That can't be avoided with real names (Patel, Reddy, Nair and Deshmukh are on the list because they are everywhere). So the list keeps to widely shared names, leaves out those used as an insult, and the game never links a family name to work, money, character, place or a vote; no text remarks on one.
- A test holds that: no rule reads the family name or the group.

### 3.7 The founder's family name (N1)

| Rule | Behaviour |
| --- | --- |
| A new town | A third box, *Family name*, on the card that names the founder and the town (spec 034), with a suggestion and a dice; it may be left empty |
| A town that exists | The first time it is opened with this rule, a card with that one box; free. If the founder's name already has two words ("Keyur Patel"), the last one is offered as his family name and the first stays; another family name takes that last word's place |
| Left empty | *Your family* keeps a row to add it, free, at any time |
| Valid | As the founder's name (2 to 16 Latin letters, tidied, spec 034) |
| Who carries it | The founder, his wife, their children, a son's bride and grandchildren. A daughter who marries away takes her husband's |
| Yours alone | No other family is given it. On the first card, a townsman's family that had just been given the same name gets another before anyone sees it. Added or changed later, a family that already has it keeps it (the one other way a full name can come twice) |
| The dice | A new first name brings a family name that belongs with it, unless the player typed one; the family die always turns, to a name nobody in the town has while there are five such; a bride's and children's suggestions belong with the founder's name |
| Changing it | Within the founder's one paid rename (5,000, spec 034): one payment changes his first name, his family name or both, then both are set for good. Adding an empty one never uses it up |

## 4. Data

| Definition | Field | Type | Notes |
| --- | --- | --- | --- |
| `people.json` | `names[]` | id, gender, group | 600 (40 today) |
| `people.json` | `familyNames[]` | id, group | 150 |
| `people.json` | `nameGroups` | id, share, which first-name lists it may use | shares sum to 100 |
| `people.json` | `namesKeptApart` | pairs of ids | the annex, and the game's own characters: a rival (Mohan Reddy), two advisors (Sunita Verma, Meena Rao) and an investor (Prakash Joshi) |
| `strings/en.json` | `name.*`, `surname.*` | text | 710 new lines. The lists are added to at the end, never reordered (the Chronicle keeps a name by its place) |

**Events and phone notes:** the events that carry a person's name today (`FamilyMovedIn`, `HouseholdLeft`, `CitizenRetired` and the like) carry the family name too, so a note can show both.

**State** (save schema 42, with spec 047): a family name on each citizen, hand, labourer, applicant, business worker, night worker and public post, by its id, and the founder's as the text the player typed. Hashed once set. The first names already are saved by id, so a longer list changes no saved town.

## 5. Commands and events

| Command | Change | Rejected when |
| --- | --- | --- |
| `NameTown` | gains the founder's family name (may be empty) | not valid (§3.7) |
| `SetFamilyName` | new: a founder without one adds it, free | he has one; not valid |
| `Rename` (the founder) | takes a first name, a family name or both, for one price | already used; too little money; not valid |

No new events.

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Choose your family name | free | your wife, children, brides and grandchildren carry it | none | changed once, 5,000 |

## 7. UI

Preview 74, before any UI code: the naming card with its third box, the one-box card of a town that exists, a person's card, the hiring board, the People page, a letter and a phone note with full names, at 100% and 125% text.

```
Hiring board                              A house of flats
  Farm hand                                 Ground 1   The Patil family       2,750
    Ramesh Patil      good at farming       Ground 2   The Shaikh family      2,750
    Ayesha Khan       quick to learn        First 1    The Reddy family       2,970
```

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | The lists have 300, 300 and 150 names, no repeats, 2 to 12 letters (an apostrophe allowed), every one with its text, shares of 100 | `NamesContentTests.Lists` |
| AC-2 | In a town of 2,500 made by the test builder no two living people share a full name except as §3.2 allows, and no first name is held by more than 8 | `NameTests.NoneTwice` |
| AC-3 | A household shares its family name; birth, a bride, a daughter and a son's own household follow §3.3 | `NameTests.Families` |
| AC-4 | A family's first names come from its group's lists | `NameTests.NoneTwice` |
| AC-5 | No name of §3.2's *kept apart* is ever given | `NameTests.NoneTwice` |
| AC-6 | The same seed gives the same names | `NameTests.SameSeed` |
| AC-7 | A schema 41 town: first names kept but for the younger of two alike in a family, family names given, chosen names untouched, none twice, the Chronicle's entries follow a changed name | `MigrationTests.Names42`, `MigrationTests.Names42_ALargeTown` |
| AC-8 | No rule outside naming reads the family name or its group | `NameTests.NothingReadsIt` |
| AC-9 | Every screen of §3.4 shows the right form; nothing is cut off at 125% (also seen in the Editor by scripted touch) | `NameFormTests.EachPlace`, `SheetLayoutCheck` |
| AC-10 | The founder's family name: set at the start, at the first opening of an older town, or later; carried as §3.7 says; no other new family gets it; one paid rename covers both names | `NameTests.Founder`, `NameFormTests.TheFoundersFamilyName`, `NameFormTests.TheDice`, `MigrationTests.Names42` |

## 9. Balancing hooks

No number changes, but a given seed's town will differ: more names and the roll for man or woman change who comes. The averages stay. The golden replays that hold people are written again once, in the same commit, and checked to differ only in people. It shares spec 047's `balance.yml` run.

## 10. Questions closed with the owner

| # | Question | Decision |
| --- | --- | --- |
| N1 | Does the founder have a family name too? | **Closed (the owner, 2026-12-27): A.** Yes, one the player chooses, free (§3.7) |
| N2 | In an older town, two people of one family with the same first name would now share a full name. Change one? | **Closed (the owner, 2026-12-27): A.** The younger one gets a new first name, once (§3.5) |

## 11. Cut first

1. The family's head beside two families of one name.
2. The groups (every family then draws from one list).

## Annex: the names

### Shared (north and centre)

- **Men (97):** Aditya, Ajay, Alok, Amit, Anand, Anil, Arjun, Ashok, Ashwin, Bharat, Bhola, Bhuvan, Brijesh, Chandan, Chetan, Deepak, Devendra, Dhruv, Dilip, Dinesh, Gaurav, Girish, Gopal, Govind, Hari, Harish, Hemant, Jagdish, Jitendra, Kailash, Kamal, Kapil, Karan, Keshav, Kishore, Krishna, Kunal, Lalit, Laxman, Lokesh, Madan, Mahesh, Manish, Manoj, Mayank, Mohan, Mukesh, Nakul, Nandan, Narayan, Naresh, Naveen, Neeraj, Nitin, Pankaj, Pawan, Pradeep, Prakash, Pramod, Pranav, Prem, Rahul, Rajendra, Rajesh, Raju, Rakesh, Raman, Ramesh, Ranjit, Ravi, Rohan, Rohit, Sachin, Sagar, Sandeep, Sanjay, Satish, Shankar, Shyam, Subhash, Sudhir, Sumit, Sunil, Suresh, Tarun, Uday, Umesh, Varun, Vijay, Vikas, Vikram, Vinay, Vinod, Vishal, Vivek, Yash, Yogesh
- **Women (103):** Aarti, Alka, Amrita, Anita, Anjali, Anu, Aparna, Archana, Aruna, Asha, Babita, Bharti, Bimla, Chandni, Chhaya, Deepa, Deepika, Devika, Divya, Durga, Ganga, Gayatri, Geeta, Hema, Indira, Indu, Jaya, Jyoti, Kajal, Kalpana, Kamala, Kamini, Kanchan, Karuna, Kavita, Kiran, Komal, Kusum, Lakshmi, Lalita, Lata, Leela, Madhu, Mala, Malti, Mamta, Manisha, Manju, Maya, Meena, Meera, Megha, Mohini, Namrata, Neelam, Neeta, Neha, Nirmala, Nisha, Padma, Pallavi, Parvati, Pooja, Poonam, Prabha, Prema, Priya, Pushpa, Rachna, Radha, Rajni, Ranjana, Rashmi, Rekha, Renu, Ritu, Roopa, Sandhya, Sangeeta, Sapna, Sarita, Saroja, Savitri, Seema, Shalini, Shanti, Sharda, Shashi, Shobha, Sita, Smita, Sneha, Sudha, Suman, Sunita, Sushma, Swati, Tara, Uma, Urmila, Usha, Vandana, Vidya
- **Family names (29):** Agarwal, Bansal, Bisht, Chauhan, Choudhary, Dubey, Goyal, Gupta, Joshi, Kumar, Mishra, Mittal, Negi, Pandey, Parmar, Rathore, Rawat, Sahu, Saini, Saxena, Sharma, Shekhawat, Shukla, Sisodia, Solanki, Srivastava, Tiwari, Tripathi, Verma

### West

- **Men (35):** Balwant, Bhaskar, Bhavesh, Chirag, Dattatray, Dhaval, Eknath, Ganpat, Hardik, Hitesh, Jayesh, Jignesh, Ketan, Kirit, Mangesh, Mitesh, Namdev, Nikhil, Nilesh, Omkar, Pandurang, Paresh, Parth, Prasad, Rajaram, Sadashiv, Sameer, Sharad, Shripad, Siddharth, Tukaram, Tushar, Vasant, Vipul, Yashwant
- **Women (32):** Anuradha, Ashwini, Bhavna, Godavari, Hansa, Hetal, Jagruti, Jalpa, Janaki, Ketaki, Kinjal, Krupa, Minal, Mrunal, Nanda, Nayana, Nimisha, Parul, Pinal, Pratibha, Rohini, Rupal, Sayali, Shubhangi, Sindhu, Sonal, Sulochana, Supriya, Tejal, Ujwala, Vaishali, Varsha
- **Family names (31):** Apte, Bhatt, Bhosale, Chavan, Dave, Desai, Deshmukh, Deshpande, Gaikwad, Gokhale, Jadhav, Kadam, Kale, Kulkarni, Makwana, Mane, Mehta, More, Naik, Parikh, Patel, Patil, Pawar, Rana, Sawant, Shah, Shinde, Thorat, Trivedi, Vaghela, Vyas

### South

- **Men (37):** Ananth, Anbu, Balaji, Basavaraj, Biju, Chandrappa, Ganesan, Gopalan, Ilango, Jagannath, Karthik, Kumaran, Madhavan, Mani, Manikandan, Manjunath, Murugan, Nagaraj, Narasimha, Padmanabh, Prabhu, Raghavan, Rajeev, Ramana, Saravanan, Selvam, Senthil, Shivappa, Sivakumar, Sreekumar, Sridhar, Srinivas, Subbarao, Unni, Vasudevan, Veeranna, Venkatesh
- **Women (33):** Ambika, Ammini, Bhanumathi, Bharathi, Bindu, Chitra, Eswari, Girija, Gowri, Hemalatha, Jayanthi, Kamakshi, Kanmani, Kokila, Malar, Mangai, Meenakshi, Nalini, Ponni, Rajeshwari, Remya, Revathi, Saraswathi, Selvi, Shenbagam, Sreeja, Sugandhi, Sumathi, Tamilselvi, Thenmozhi, Valli, Vasantha, Yamuna
- **Family names (17):** Acharya, Bhat, Gowda, Hegde, Kamath, Kurup, Menon, Murthy, Naidu, Nair, Pai, Panicker, Pillai, Rao, Reddy, Shetty, Varma

### East

- **Men (33):** Anirban, Arindam, Bikash, Bimal, Bipin, Debashis, Dharani, Dipankar, Goutam, Haradhan, Hemanta, Jyotirmoy, Kanai, Lakhan, Madhab, Nimai, Niranjan, Nitai, Pabitra, Partha, Pitambar, Pradip, Purna, Ranjan, Sanjib, Shyamal, Sourav, Subrata, Sudarshan, Swapan, Tapan, Tarak, Utpal
- **Women (33):** Anindita, Aparajita, Arpita, Banani, Basanti, Bela, Bina, Chaitali, Debjani, Dipali, Gouri, Jharna, Kakoli, Lipika, Mitali, Moushumi, Nandini, Paramita, Piyali, Purnima, Ratna, Rina, Sharmila, Shefali, Shikha, Shipra, Shyamali, Sreemoyee, Sumitra, Sutapa, Tapati, Tulsi, Uttara
- **Family names (32):** Banerjee, Behera, Bhattacharya, Biswas, Bora, Bose, Chakraborty, Das, Dey, Dutta, Ganguly, Ghosh, Gogoi, Jena, Kalita, Kundu, Majumdar, Mitra, Mohanty, Mondal, Mukherjee, Nandi, Nayak, Pal, Panda, Patnaik, Roy, Saha, Sahoo, Sarkar, Sen, Swain

### Punjab

- **Men (30):** Amrik, Balbir, Baldev, Bhupinder, Charanjit, Daljit, Gurdev, Gurmeet, Gurpreet, Harbans, Harjit, Harpreet, Inderjit, Jagjit, Jasbir, Jaspal, Karamjit, Kirpal, Kuldeep, Lakhbir, Manpreet, Mohinder, Navjot, Paramjit, Parminder, Rajinder, Satnam, Sukhdev, Surjit, Tejinder
- **Women (18):** Balwinder, Gurleen, Harjeet, Harleen, Jasleen, Jaspreet, Jaswinder, Kamaljeet, Kulwinder, Manjeet, Navneet, Rajwinder, Ramandeep, Ranjeet, Simran, Sukhwinder, Surinder, Veerpal
- **Family names (16):** Bajwa, Bedi, Brar, Cheema, Dhaliwal, Dhillon, Gill, Grewal, Mann, Randhawa, Sandhu, Sekhon, Sidhu, Singh, Sodhi, Virk

### Muslim

- **Men (48):** Abdul, Ahmed, Akbar, Ali, Altaf, Amir, Anwar, Arif, Aslam, Ayub, Aziz, Bashir, Farid, Farooq, Feroz, Habib, Hamid, Hanif, Haroon, Hasan, Ibrahim, Imran, Iqbal, Irfan, Ismail, Jamal, Javed, Karim, Khalid, Mahmood, Mansoor, Mubarak, Mushtaq, Nadeem, Nasir, Qasim, Rafiq, Rashid, Rizwan, Saleem, Shahid, Shakeel, Tariq, Usman, Wasim, Yusuf, Zahid, Zubair
- **Women (51):** Afreen, Aisha, Amina, Anjum, Asma, Ayesha, Bilkis, Farah, Farida, Fatima, Gulnaz, Hamida, Hasina, Heena, Jamila, Khadija, Mariam, Mumtaz, Munira, Nadia, Nargis, Nasreen, Nazia, Nilofer, Noor, Parveen, Rabia, Rahima, Razia, Rehana, Rubina, Ruksana, Saba, Sabina, Sadia, Saira, Sajida, Sakina, Salma, Shabana, Shabnam, Shaheen, Shahida, Shirin, Sultana, Tabassum, Yasmin, Zahida, Zainab, Zarina, Zeenat
- **Family names (15):** Chaudhry, Farooqui, Hashmi, Khan, Malik, Memon, Mirza, Pathan, Qureshi, Rizvi, Shaikh, Siddiqui, Syed, Usmani, Vohra

### Christian

- **Men (20):** Anthony, Benny, Cyril, Daniel, Francis, George, Jacob, James, John, Joseph, Mathew, Michael, Paul, Peter, Philip, Simon, Stephen, Thomas, Vincent, Xavier
- **Women (30):** Agnes, Alice, Anna, Bridget, Catherine, Clara, Elizabeth, Flora, Grace, Helen, Irene, Jessy, Julie, Leena, Lily, Lucy, Margaret, Martha, Mary, Mercy, Monica, Philomena, Rita, Rosy, Ruth, Sheela, Stella, Susan, Teresa, Veronica
- **Family names (10):** Chacko, Cherian, D'Souza, Fernandes, Kurian, Lobo, Pereira, Pinto, Rodrigues, Varghese

### Never given together (well-known people, 120)

Written from memory, so not complete: a name that slips through is added to the list in `people.json`, with no other change.

Aditya Roy, Alok Verma, Amir Khan, Amit Mishra, Amit Shah, Anand Sharma, Anil Deshmukh, Anita Desai, Aparna Sen, Arif Khan, Asha Bhosale, Ashok Chavan, Ashok Kumar, Aziz Mirza, Balbir Singh, Baldev Singh, Bhaskar Jadhav, Bhupinder Singh, Bimal Roy, Chetan Chauhan, Chetan Sharma, Deepa Mehta, Dilip Kumar, Dinesh Sharma, Dinesh Trivedi, Eknath Shinde, Farah Khan, Fatima Shaikh, Feroz Khan, Francis D'Souza, George Fernandes, George Kurian, Goutam Ghosh, Gurmeet Singh, Harbans Singh, Hardik Patel, Harish Rawat, Imran Khan, Irfan Khan, Irfan Pathan, Jagjit Singh, Jaspal Bedi, Kailash Joshi, Kapil Mishra, Kapil Sharma, Ketan Parikh, Kiran Desai, Kiran Rao, Kishore Kumar, Krishna Menon, Kuldeep Singh, Kunal Kumar, Lakshmi Mittal, Lalita Pawar, Mahesh Bhatt, Mahesh Kale, Mamta Banerjee, Manoj Kumar, Manoj Tiwari, Mansoor Khan, Meera Nair, Michael Lobo, Mohinder Singh, Nandini Das, Narasimha Rao, Narayan Murthy, Naveen Patnaik, Navjot Sidhu, Neha Sharma, Nitin Desai, Pallavi Joshi, Pankaj Mishra, Pankaj Tripathi, Pawan Bansal, Peter Pereira, Pradeep Rawat, Pradeep Sharma, Pradip Sarkar, Pratibha Patil, Rahul Roy, Rajinder Singh, Rakesh Sharma, Ramana Reddy, Rashid Khan, Rekha Sharma, Rina Roy, Ritu Kumar, Rohan Joshi, Rohit Sharma, Rohit Shetty, Sachin Bansal, Saira Khan, Sandeep Patil, Sandeep Sharma, Shahid Khan, Sharad Pawar, Smita Patil, Sourav Ganguly, Srinivas Reddy, Subhash Bose, Subrata Mukherjee, Subrata Roy, Sudha Murthy, Sudhir Mishra, Sunil Joshi, Sunil Mittal, Sunil Shetty, Surjit Singh, Tarun Gogoi, Thomas Kurian, Tushar Mehta, Usha Mehta, Utpal Dutta, Vasant Naik, Vijay Verma, Vikas Dubey, Vikram Rathore, Yashwant Chavan, Yogesh Saini, Yusuf Pathan
