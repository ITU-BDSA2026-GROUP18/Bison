---
title: _Bison_ Project Report
subtitle: ITU BDSA 2026 Group 18
author:
- "Noel Gamsbøl github:zMyLlama"
- "Alexander H. Tuff github:ffuT"
- "Ken Y. Thomsen github:Kajsven"
- "Noah Viggo N. Lentz github:Lentz1705"
- "Badr Mansouri github:badm2003"
numbersections: true
---
# _Bison_ Project Report

### ITU BDSA 2026 GROUP 18

Our project repository is found [here](https://github.com/ITU-BDSA2026-GROUP18/Bison) and web service on Azure [here](https://bdsagroup18bison-hdeah5cre7hbbdc8.swedencentral-01.azurewebsites.net/obs).

| Name                | Email       | Github    |
| ------------------- | ----------- | --------- |
| Noel Gamsbøl        | noga@itu.dk | zMyLlama  |
| Alexander H. Tuff   | atuf@itu.dk | ffuT      |
| Ken Y. Thomsen      | keth@itu.dk | Kajsven   |
| Noah Viggo N. Lentz | nole@itu.dk | Lentz1705 |
| Badr Mansouri       | badm@itu.dk | badm2003  |

---

## Table of contents

- [1 Design and Architecture of Bison](#1-design-and-architecture-of-bison)
  - [1.1 Domain model](#11-domain-model)
  - [1.2 Architecture — In the small](#12-architecture--in-the-small)
  - [1.3 Architecture of deployed application](#13-architecture-of-deployed-application)
  - [1.4 User activities](#14-user-activities)
  - [1.5 Sequence of functionality/calls through Bison](#15-sequence-of-functionalitycalls-through-bison)
  - [1.6 Own Feature](#16-own-feature)
- [2 Process](#2-process)
  - [2.1 Build, test, release, and deployment](#21-build-test-release-and-deployment)
  - [2.2 Team work](#22-team-work)
  - [2.3 How to make Bison work locally](#23-how-to-make-bison-work-locally)
  - [2.4 How to run test suite locally](#24-how-to-run-test-suite-locally)
- [3 Ethics](#3-ethics)
  - [3.1 License](#31-license)
  - [3.2 LLMs, ChatGPT, CoPilot, and others](#32-llms-chatgpt-copilot-and-others)

---

## 1. Design And Architecture Of Bison

#### 1.1 Domain model

![](images/dc2a40db-7c33-4447-bc15-f9ba1d54221a.png)
_Figure 0 - Domain model of Bison_

In Figure 0, seen above, we have illustrated the domain model of Bison. A few constraints / rules which we were not able to visualize in the diagram, but are enforced in the codebase, are as follows:

1. A user cannot follow themselves.
2. A user cannot like a specific observation more than once.
3. `/likes` refers to the numbers of users who have liked a post.
4. When a user is deleted, their observations are pointed towards a "Deleted User", and their likes and follows are removed.

Other than the above mentioned points, the diagram is a full visualization of our datamodel and the relationship between classes. Notice also how a few of our relations, like Observation to Taxon lack any arrows. This is to indicate that we specifically made our data model such that we can traverse in both directions: Observation.Taxon and Taxon.Observation(s).

Quite a few of the classes also have self relations. For example looking at Comment, it has a reference to itself. This is because we implemented threading for comments, which is implemented by having comments reference parent comments. From that we can traverse down and render all the comments nested within each other.

#### 1.2 Architecture — In the small

![Bison Onion Architecture](images/3f5bb918-5428-42f1-b171-7e64135917b9.png)
_Figure 1 - Diagram of the Bison projects onion architecture_

#### Domain Entities

In the core we have our different DbObjects i.e the entities, and interfaces like: User.cs, Taxon.cs, or IPostRepository.cs, and more.

#### Repository Interface & Service Interface

Next in our program we've combined the service and interface layer since they both only reference the Domain. In _Bison.Repository_ EF Core data access is implemented with the Domain interfaces. In the _Bison.Service_ the logic of the webapp is implemented.

#### Infrastructure

Finally, in the outer layer our web pages exists alongside all our tests. For the webpages we've used Razor to implement them.

#### 1.3 Architecture of deployed application

![Deployment Diagram](images/8bae8614-fa51-4b85-a215-352523e69b4f.png)
_Figure 2 - Deployment diagram of Bison_

We host our web app on Microsoft Azure, which is a cloud platform, hence it not being labeled as a device. The web app runs ASP\.NET Core 8, which is running Bison.Razor.dll, which communicates with the database through EF Core and GitHub and a users web browser through HTTPS. The web browser also communicates with GitHub through HTTPS. All links to GitHub OAuth are however optional, since they only happen when a user signs in with GitHub.

#### 1.4 User activities

![User Journey](images/6f5232c7-d2fc-4cff-96fe-42cacef7faed.png)
_Figure 3 - Diagram of a typical User Journey through Bison_

The first section of the diagram illustrates the features available to an unauthenticated user. As the user performs multiple tasks available to an unauthenticated user, the user eventually reaches a feature which requires authentication, which is the point where the user can choose to authenticate themselves. If a user gets authenticated, they get access to explore a bunch of new features in Bison. If the user chooses to not authenticate themselves, they can continue to browse through the features supported to unauthenticated users, illustrated in the first part of the diagram.

#### 1.5 Sequence of functionality/calls through Bison

![](images/813e3375-5d46-42eb-8c64-ecbe9018d4fe.png)
_Figure 4 - Sequence diagram of Bison receiving GET request_

The sequence diagram shows the calls made throughout the codebase during a common scenario: Visiting the site and filtering the public timeline by taxon. As the initial GET request reaches the PublicModel, the page delegates our request to ObservationService which calls into PostRepository to retrieve the taxon from the database, subsequently a branch is reached represented by the alt frame. If the taxon cannot be found or is invalid, we receive the plain paged observations. In the case we _do_ find the taxon, our observations are filtered through the dafny function.

Beyond the alt frame, observations which have been liked by the signed-in user are resolved and get attached to their respective view models and thus the page can render the like count. Finally our ObservationViewModel list can be returned to PublicModel and Public.cshtml can be rendered and sent back with the HTTP 200 response.

#### 1.6 Own Feature

In Week 13 of the project we had to implement our own custom feature for the Bison Project. We decided to lean into the social media aspect, and add more ways for the community to engage with each other. This included adding likes to observation posts and making users able to follow other users.

Before developing these two features we set some criteria. First of all for likes we wanted them to be optimistic. When liking a post it should immediately be reflected in the like count, and only fallback if something goes wrong. For following it should be possible to visit another user's profile and follow them. Following a user will make their observations show up in your following feed.

For actually developing the feature we decided to try a different approach. If we beforehand discussed the feature and came to an agreement on the specification, could we then guide an LLM into developing the feature, in the style of our existing project structure, and how do we go about verifying the code, ensuring quality and a mostly bug-free implementation?

The initial most important part of developing fully with AI, is coming to an agreement, please refer to the [prompt](https://github.com/ITU-BDSA2026-GROUP18/Bison/pull/90#issuecomment-7220929025). By prompting the AI to: _"[...] ask any questions if you need to, instead of just winging it"_, we are then encouraging it to find weak spots in the initial prompt. Otherwise it will be more likely to decide on its own or potentially neglect flaws.
Additionally we want to ensure that enough context is pulled before the AI decides on its approach. Modern reasoning models have gotten quite good at this on their own, but to be safe we ask it to: _"Make a plan first so you can tick it off as you go."_. This has the goal of hopefully forcing the model to gain enough understanding before building, such that it doesn't miss important architectural decisions.

For review we use our standard approach, as when we are developing features without the usage of AI. New features should not break the existing pipeline, they should be properly formatted, and they should preferably come with passing tests. Additionally code is always reviewed by another member of the group. In this case Noel wrote the initial prompt, reviewed the AI's thought process and work, then tested the implementation by running it in their browser. Afterwards Ken also reviewed the code through the PR and tested the implementation.

## 2. Process

#### 2.1 Build, test, release, and deployment

![UML Activity Diagram](images/4a76ed80-79a5-4474-b1ff-f1d41f7f77a8.png)
_Figure 5 - UML Activity Diagram of Bison CI/CD Pipeline_

The Build and Test workflow runs on a _push_ or when opening a _pull request_(PR) to the main branch. Formatting is only checked on a PR not a direct push to main. After potentially verifying formatting, it checks out/copies the repository to a GitHub virtual machine running the workflow. Then .NET is set up, tools are restored and the Dafny file is translated to C# code and verified. Afterwards we build debug and release, install playwright and run the tests. If they pass, the self-contained builds are published.

The release and deploy workflow starts by checking out, setting up .NET, compiling Bison.Razor, and publishing the release build, then uploading it as a GitHub artifact. Afterwards the deploy job runs, which needs the build job to succeed first. It downloads the artifact, logs in to Azure and deploys it to the production slot.

Both workflows run in parallel on a push to main. Nothing makes the deploy wait for the tests, formatting check or Dafny verification. A failing test does not block deployment, hence we shouldn't push to main directly but open a PR first.

Note: There are two more workflows which aren't on the diagram, because they don't relate to build, test, release, and deployment. They relate to issues - Adding a label, an initial comment, marking issues as stale, and closing inactive issues. More specifically they close after 10 days.

#### 2.2 Team work

![Project Board](images/2cb87942-9663-4012-bc44-21147802bfd3.png)
_Figure 6 - Screenshot of project board right before hand-in_

As can be seen on the board we have three issues, which were not resolved:

1. Users are not able to choose a license when uploading an image.
2. Taxons are chosen/selected by their ID and not by name.
3. Users cannot vote on proposals and an author on an observation can't choose to accept a proposal to correctly label their own observation with said proposals taxon.

Furthermore, additional tests, mainly unit-testing and fuzz testing, would be important to further ensure correctness of our code.

![Team Work Activity Flow](images/9a9fa6c3-bbee-494f-9faa-ba1fe3f44072.png)
_Figure 7 - Activity diagram of team work process._

Once the project description for a given week is released, we get together and create issues accordingly following the user story format. We then agree on who does what, and assign each other accordingly. At first we collaborated to a higher degree including pair programming, but as we progressed we found it less necessary. Once we make a branch we assign it to an issue which automatically closes and gets moved to done in our project board upon a merge to main, which happens after a minimum of one other person reviewing the pull request.

#### 2.3 How to make Bison work locally

##### Prerequisites

- Make sure you have git installed. If not, you can install git [here](https://git-scm.com/install/).
- Make sure you have the .NET 8 SDK installed (or a newer SDK plus the ASP.NET Core 8.0 runtime). If not, you can install it [here](https://dotnet.microsoft.com/en-us/download/dotnet).

##### Running the application

1. Open your terminal and follow the next steps.

2. Clone the project:

```bash
git clone https://github.com/ITU-BDSA2026-GROUP18/Bison.git
```

3. Change directory to the cloned project:

```bash
cd Bison
```

4. Restore dotnet tools (optional if doing run):

```bash
dotnet restore
```

5. Build the project (optional if doing run):

```bash
dotnet build
```

6. Run the project, scoped to only the web project:

```bash
dotnet run --project src/Bison.Razor
```

7. Open any browser
8. Go to: http://localhost:5273
   If that doesn't work try: http://127.0.0.1:5273

#### 2.4 How to run test suite locally

Assuming the GitHub repository is already cloned and the code is on your machine. All you need to do is sit in the root of the repository, `BISON/`, then in the terminal type:

```bash
dotnet test tests/[testname]
```

We have 4 different test suites, so replace [testname] with whichever one you want to run

- API.Tests
- Bison.Playwright.Tests
- ObservationFilter.Tests
- Repository.Tests

All tests should run without any more work. Except for the Playwright tests, which needs Chromium. To install it you need to run the following commands

```bash
dotnet build tests/Bison.Playwright.Tests
pwsh tests/Bison.Playwright.Tests/bin/Debug/net8.0/playwright.ps1 install chromium
```

Then running the test is the same as the example above. Furthermore, there are a few different launch settings for the playwright tests, which can be seen in the [repository's readme](https://github.com/ITU-BDSA2026-GROUP18/Bison/tree/main#playwright-tests-e2e-and-ui).

- API tests are integration tests which uses a temporary database.
- ObservationFilter tests are unit tests for the taxon filter.
- Repository tests are a mix of unit and integration tests.
- The playwright test are end to end, and ui tests.

## 3 Ethics

#### 3.1 License

We have decided on the MIT license, because it's very commonplace in open source projects, and we support open source. If anyone can find use in our code and project we endorse it. Furthermore many of the used dependencies also use the MIT license.

#### 3.2 LLMs, ChatGPT, CoPilot, and others

Throughout the project LLMs were made use of to both get a better grasp of the concepts that we were introduced to throughout the course, as well as assisting us in the programming process, with attribution given to the commits that had LLM-generated code.

The most common model involved in the process was Claude, it was often used in a pair programming-like fashion. Whenever directly generated code was in play, we attempted to prioritize getting more pairs of human eyes on it during the review process to validate the code's correctness. Various other LLMs including Copilot and ChatGPT, were also used sporadically during development for quick insight on subjects.

Overall the use of LLMs made the process quicker, since new concepts/libraries were more easily implemented, with more in depth explanations from the LLMs context when given the bison projects source.

---
