# Bison Project Report

**ITU BDSA 2026 Group 20**

<table>
<tr><td>Sean Dionisios Pettas</td><td>• <code>sedp@itu.dk</code></td><td>• <code>github:Peachy006</code></td></tr>
<tr><td>Gabriel Efferbach</td><td>• <code>gaef@itu.dk</code></td><td>• <code>github:efferbach92-cmyk</code></td></tr>
<tr><td>William Noes-Rasmussen</td><td>• <code>wino@itu.dk</code></td><td>• <code>github:WillNoes</code></td></tr>
<tr><td>Oskar Stefanski</td><td>• <code>osks@itu.dk</code></td><td>• <code>github:OssieFromDK</code></td></tr>
<tr><td>Mikkel Thomsen</td><td>• <code>mikth@itu.dk</code></td><td>• <code>github:Mythical2305</code></td></tr>
</table>

December 20, 2026 ● <https://github.com/ITU-BDSA2026-GROUP20/Bison>

---

Course:  
Analysis, Design and Software Architecture  
Course Manager: Eduard Kamburjan  
Teaching Assistant: Mads Christian Ørskov Koldenborg  
![image](./Bilag/BisonLogo.png)  
Course code:  
BSANDSA1KU  
![image](<./Bilag/ITU_logo_DK .jpeg>)

# Design and Architecture of Bison

## Domain model

### Overview

Bison is a platform for birdwatchers, where users can post observations
of different birds they have spotted and share them with the community.
Every user who creates content on the platform is represented by an
`Author`. When creating an `Observation` it can be optionally stated
which species (`Taxon`) the author believes the bird to be, and other
users can respond with a `Proposal` suggesting a different species.
Users can also create a `Comment` on observations to discuss the
observation. Species are organized in a hierarchy such that each `Taxon`
can have a parent and several children.

Activity on the platform will earn the author experience points (XP)
which will help them advance through tiers of a battlepass. Each tier
can unlock a `BattlePassItem`: either an `Unlock`, which will reward a
new feature for the author such as embedding GIFs in their content, or a
`ReSkin`, which changes the colors of the entire site.

<figure id="fig:bison-domain-model">
<img src="./Bilag/bison-domain-model.png" />
<figcaption>Bison Domain Model. This diagram illustrates the Bison
domain model and how these concepts relate to each other</figcaption>
</figure>

### Sub-domains

The domain model can be split into three different sub-domains as is
also shown in the domain model figure above.

#### Observations

The observation sub-domain represented by `Bison.Core.models` is the
core of the Bison application. This domain contains all the content
created by users like `Observation`, `Comment` and `Proposal`, together
with the `Author` who created it. It also contains the `Taxon` hierarchy
which is used to identify the species of the birds observed. Comments
and proposals cannot exist on their own without an observation, they
always belong to one observation and would be deleted with it. A
proposal must point to exactly one taxon, while the taxon of an
observation is optional, since an author might not know the species at
the time of posting. If a photo is attached to an observation, the
author must also choose a `PhotoLicense` for it.

#### Battlepass

The battlepass sub-domain is represented by
`Bison.Core.models.BattlePass` and contains the rewards for the
battlepass. Each `BattlePassItem` belongs to a specific tier and the
tier is either free or paid, and there can at most be one free and one
paid item per tier. Each author's progress is not stored in this domain
but directly on the `Author` itself as `CurrentXP`, `BattlePassTier` and
`BattlePassUpgraded`. An author's unlocks is therefore never stored in
the database but instead computed by `Author.HasUnlocked`. The only
thing regarding the battlepass stored in the database is which `ReSkin`
the author has equipped so it will match again next time they visit.

#### Identity

The identity sub-domain consists of `Bison.Infrastructure` and ASP.NET
Core Identity, and handles accounts and login. An `ApplicationUser`
extends ASP.Net's `IdentityUser` and is used for logging in via either
password or through GitHub OAuth. The IdentityUser is kept separate from
`Author` and they are linked through the optional `AuthorId`, and an
author is first created when the user creates content or chooses a
username.

`Author` is the class that ties all three sub-domains together. It is
referenced by the account in the identity sub-domain, it writes the
posts in the observation sub-domain and finally it stores the progress
used by the battlepass sub-domain.

### Abstraction

Abstraction is used in the domain model both to reduce the duplication
between related concepts and to hide the implementation details behind
simpler interfaces. This helps keep the individual classes small and
lets the rest of the application only depend on general concepts rather
than specific implementations.

`Observation`, `Comment` and `Proposal` all have a lot in common: they
all have some text, a timestamp and an author. Instead of repeating
this, they all inherit from the abstract class `Post` and then each
subclass only adds what is specific for it. An example would be the
photo and taxon of an observation. This means that an `Author` has a
single list of `Posts` containing all three kinds instead of individual
lists with each.

The battlepass uses the same idea where `BattlePassItem` is abstract and
holds the tier and whether the item is paid or free, and then the sealed
subclasses `ReSkin` and `Unlock` hold the actual reward information.
When items are shown to the user, the service then checks the type of
each BattlePassItem and casts it to the matching DTO, so the DTO's also
follow the same hierarchy as the entities.

In most places entities are not passed directly to the front end but
instead the service layer converts the entities into DTOs such as
`ObservationDTO` which only contain exactly what the page needs. This
data access goes through the repository interfaces defined in
`Bison.Core` and are implemented in `Bison.Infrastructure` so the domain
doesn't depend on Entity Framework.

## Architecture — In the small

The architecture of Bison is built using the onion architecture, with
one ring for each of the three projects in `src/`: `Bison.Core` in the
centre, `Bison.Infrastructure` around it, and `Bison.Razor` as the
outermost ring. The figure below shows the three rings as nested frames
inside one another. Each box inside the rings is a folder or file from
the code base and briefly describes what kind of code it contains. With
the onion architecture, an outer ring may depend on the rings inside it,
but never the other way around and this matches the project references
from our source: `Bison.Infrastructure` references `Bison.Core`,
`Bison.Razor` references both, and `Bison.Core` references nothing.

<figure id="fig:bison-onion-architecture">
<img src="./Bilag/bison-onion-architecture.png" />
<figcaption>Bison Onion Architecture. This diagram illustrates the onion
architecture of Bison, showing which code sits in what ring</figcaption>
</figure>

#### Core

The center of the onion contains the entities from the domain model
section, together with the behavior that only depends on themselves such
as `Author.AddXp`. This ring also contains the repository interfaces,
which describe what data access the application needs without
implementing how it is done and the DTOs that get passed to the pages.
Last it also holds the rules for public usernames in `utils/` and the
dafny taxon filter verification in `dafny/`. `Bison.Core` does not have
any dependency on either Entity Framework Core or ASP.NET and can be
tested and run without any database or web server.

#### Infrastructure

The middle ring of the onion handles everything about storing data. It
contains the `Database` context, the repository implementations and the
migrations, all using Entity Framework Core with SQLite. Because the
context also stores the ASP.NET Identity tables where `ApplicationUser`
lives as well. The initializers that seed the database with taxons,
sample data and battlepass tiers also live here and
`DependencyInjection.cs` registers all of it in ASP.NET's dependency
injection container.

#### Web

The final outer ring contains the Razor Pages, the shared partial views,
static files and small UI helpers. The `ObservationService` also lives
in this ring and it contains the rules of the application, such as
validating new posts being created and awarding XP to authors. It also
converts entities into DTOs before they reach the final front end pages.

#### Dependency inversion

The `ObservationService` needs to read and store data, but the code that
does the actual interacting with the database lives in the
Infrastructure ring. The service only uses the repository interfaces
defined by `Bison.Core` and calls `AddBisonInfrastructure` at startup to
register the implementations from `Bison.Infrastructure` behind those
interfaces. This makes sure that no page ever accesses the database or
the repositories directly and that all data goes through
`ObservationService`.

#### Reflections

Reflecting on the architecture now, a thing which could be improved is
that post validation and XP rewards are currently placed in
`ObservationService`, in the Web ring instead of in the Core ring, which
makes testing them require the web project. This is also why our Tests
reference the web project to create an ObservationService. These could
be enforced on the Post model itself inside of the Core like having a
`IsValidText()` or `XpReward` value that each implementation could set.

## Architecture of deployed application

#### Deployment Architecture

Bison runs on a single Azure App Service, which runs on a Linux
operating system with .NET 8. Bison.Razor, Bison.Core, and
Bison.Infrastructure are all deployed together with the SQLite database
being stored at `/home/data/bison.db` and the photos at
`/home/site/wwwroot/wwwroot/uploads`.

<figure id="fig:bison-deployment">
<img src="./Bilag/Architecture_of_deployed_application.png" />
<figcaption>Deployment Diagram of Bison</figcaption>
</figure>

#### Communication and Data Flow

Our program makes sure that all communication between users and the
Azure web app are gone through HTTPS requests. We use
`UseHttpsRedirection()` to redirect incoming HTTP requests to HTTPS,
ensuring that users are directed towards a secure connection.

The application logic is primarily handled by our service layer, which
retrieves and modifies data through repository interfaces implemented in
`Bison.Infrastructure`, which uses Entity Framework Core to access the
SQLite database.

When a user interacts with Bison, be it posting observations or
accessing data throughout the pages, either a `GET` or `POST` request is
sent from their browser through HTTPS to the Azure web app, where it is
routed to an appropriate Razor Page. Once the request has been
processed, the Razor Page generates an HTTP response that is returned to
the user's browser over HTTPS.

#### Configuration and External Services

When utilizing Azure web apps, we need to configure said app with
environmental variables which we are then able to fetch from the code.
The variables we have set up for our deployment are the GitHub
`Client Secret`, the `Client ID` and the SQLite database path. The
`Client Secret` and `Client ID` are copies straight from our OAuth
deployment app, whereas the SQLite database path is configured through
the environment variable. Having the storage in this path, persists our
data after each reset or redeployment when pushing new pull requests.
Without the path in the environment variables, the application defaults
to storing the SQLite database in the operating system's temporary
directory. Since this is not persistant in the app, the database could
be lost when the application container is replaced, for example during a
redeployment following a merged pull request, or during an application
restart.

#### Limitations for deployment

Since our project only has 1 GB of storage available from the student
programme, the amount of data we can store is limited. This is mostly
relevant for uploaded photos, which will make up for a lot of the space
used, and we need to be able to handle the problem, when our program has
reached its limit. If the storage limit is reached, new files and
database changes may fail, affecting the following functionality:

- Creating Observations with and without photos

- Registering accounts

- Posting comments and proposals

- Updating battlepass progress

## User activities

Bison supports two user roles: visitors and authenticated users. The use
case diagram in figure [4](#fig:use-case) illustrates the functionality available to
each role. Authenticated users have access to all public functionality,
as well as additional features such as creating observations, posting
comments and proposing taxons.

<figure id="fig:use-case">
<img src="./Bilag/Bison User Activities .png" />
<figcaption>Bison use case diagram</figcaption>
</figure>

When a visitor opens Bison, the public timeline is displayed. Visitors
can browse and filter observations without authentication.
Figure [5](#fig:user-journey) illustrates typical user journeys,
including authentication through email or GitHub and the creation of a
new observation after signing in. Once an observation is successfully
created, Bison displays its details page.

<figure id="fig:user-journey">
<img src="./Bilag/Activity Diagram User Journey.png" />
<figcaption>Activity diagram illustrating typical user journeys in
Bison</figcaption>
</figure>

## Sequence of functionality/calls through Bison

The figure below shows the flow of what happens when an unauthorized
user requests the root endpoint of Bison, until the fully rendered page
is shown to the user. The diagram contains several kinds of messages
including HTTP requests and responses between the browser and ASP.NET
Core, method calls between our C# classes, LINQ queries to Entity
Framework Core and the SQL queries that EF Core sends to SQLite.

![image](./Bilag/bison-request-sequence.png)

#### Request and middleware (messages 1 - 8)

The browser will begin by sending a `GET` request to the root without
any authentication cookie. The request then passes through the ASP.NET
middleware which will map the root to the `Public` page, since
authentication finds no cookie it marks the user as anonymous, and
authorization lets the request through since the page doesn't require
login. ASP.NET Core will then create a `PublicModel` through dependency
injection, together with an `ObservationService` and calls `OnGet()`.

#### Loading data (messages 9 - 46)

`OnGet()` then makes three calls to `ObservationService`: All
observations, the taxons for the filter dropdown and the first page of
the public timeline. Each of the calls follows the same pattern through
the onion layers where the service calls a repository, the repository
then builds a LINQ query, EF Core translates it into SQL and sends it to
the SQLite database, and then the rows come back as entities. The
service then converts the entities to DTOs before returning them to the
page. To have the author's badge on each observation, the service also
fetches the battlepass items once and reuses them for the rest of the
requests.

#### Rendering (messages 47 - 54)

When the original `OnGet()` returns, ASP.NET Core will render
`Public.cshtml` with the taxon filter and the list of observations, and
then the layout around it. The layout will ask `UserManager` for the
current user to apply any equipped re-skins and `_LoginPartial` will ask
`SignInManager` if the user is signed in or not. Since the user is not,
both answers come back without any database lookups and the page shows
links to register and log in instead of the user menu which would show
when you're logged in.

#### Final response and static files (messages 55 - 61)

ASP.NET Core returns the HTML with status `200 OK`. The browser will
then requests the different files the HTML refers like the stylesheet,
the favicon, the logo etc. These are served directly as static files and
after getting these the browser finally renders the complete page for
the user.

## Own Feature

### Overview

For the custom feature we chose to implement the functionality of a
battlepass. A battlepass has multiple tiers containing many bountiful
rewards. The pass includes both a free and a premium tier, the premium
tier can be unlocked using the button on the battlepass page. Normally
in games or likewise media, the premium is unlocked through payment. For
ease of functionality and testing purposes, a button for unlocking the
pass is included on the battlepass page. The goal of the battlepass is
to retain users, and to encourage activity on the Bison platform.

We also chose to implement the battlepass to challenge ourselves. We
found it interesting to explore the mechanics of the battlepass, the UI
challenges, and the XP system. Along with this we allow a situation
where we can code different features such as skins for Bison, Gifs, and
badges. This resulted in some fun coding challenges.

### Implementation

The goal of the implementation was for the backend to store all the
information relevant to the user and the battlepass. Then the Razor
pages will load whatever is needed, such as skins, badges and gifs. The
Gifs have been implemented using the embedded link, e.g. from Giphy. The
frontend will then fetch and load the Gif. With the Gifs working we
could focus on the battlepass core implementation as such:

We started by applying the backend logic for the battlepass tiers. By
linking it to the IdentityUser and implementing it through the EF Core
migrations we ensure it links up well to the rest of the project.

The rewards are derived from the author's state on each request. When
the service in the backend builds the DTO, it checks for example whether
or not the author has unlocked the Gif feature, and which badge is the
highest they have unlocked. This information travels with every
observation, comment and proposal. Which in the future could call for
refactoring, but for the current scale, it works. The Razor page has
handlers for equipping a reskin, adding XP and unlocking premium. All of
them map to the IdentityUser which is currently logged in. The
battlepass page is only visible to logged in users. XP updates are just
a read-modify-write on a single row, this means that simultaneous
requests could potentially override each other, which is a problem which
would need to be fixed for production scale. This race-condition could
somewhat easily be fixed using a row level lock, or a similar execution.

The battlepass contains BattlePassItem which is an abstract class,
classes such as Unlock and ReSkin then inherit from this class. This
makes it easier for the frontend to load the relevant information such
as badges and skins when needed. The IBattlePassRepository ensures that
any implementation of the battlepass has important methods, such as
getBattlePassItem() and likewise functionality. The BattlePassRepository
then inherits from this interface.

With this implementation the battlepass worked as intended and is now
easily scalable and maintainable for any future work or scaling.

# Process

## Build, test, release, and deployment

We use GitHub Actions to ensure that when we make a new build, it passes
the requirements for our application, so that we don't deploy any
nonfunctional code that breaks the program. Every push and pull request
to main is verified, built and tested automatically, and a change is
only released and deployed to Azure once all checks have passed.  
We have two workflows: Build and Test (build_test.yml) and Release and
Deploy (main_bdsagroup20.yml). These are shown in the figure below.

<figure>
<img src="./Bilag/Activity Diagram1.png" />
<figcaption>UML activity diagram. This diagram illustrates how our Bison
application is built, tested, released and deployed.</figcaption>
</figure>

The workflow starts every time someone pushes to main or opens a pull
request into main. The first thing that happens, as illustrated in the
UML diagram, is that 'Verify Dafny spec' runs dafny verify on
Taxonomy.dfy. If Dafny proves the taxon filter correct, we continue; if
not, the workflow stops. Next, three jobs run at the same time: Build
makes sure that the code compiles, and the two test jobs make sure that
all our unit, integration and end-to-end tests pass. If any of them
fails, the workflow stops and the code has to be fixed. When everything
has passed on a pull request, the branch is ready to be reviewed and
merged into main. After a branch is merged, the Release and Deploy
workflow publishes a release build of the new version of main and
deploys it to Azure.

## Team work

We held weekly planning meetings, usually on Mondays, where we created
issues and assigned tasks for the upcoming week. Throughout development,
we coordinated our work to manage dependencies between tasks. We
followed a trunk-based development approach using short-lived branches.
Developers implemented changes, committed their work, ran tests and
created pull requests. Each pull request was reviewed by another team
member. If changes were requested, the developer addressed the feedback
before the pull request was reviewed again and merged into main.

<figure id="fig:team-workflow">
<img src="./Bilag/Activity Diagram Team Development Workflow.png" />
<figcaption>Team development workflow</figcaption>
</figure>

At the time of submission, all 43 tasks on our project board had been
completed, and no planned features remained unfinished.
Figure [8](#fig:project-board) shows the final state of our project
board.

<figure id="fig:project-board">
<img src="./Bilag/ProjectBoard.png" />
<figcaption>Project board at the time of submission</figcaption>
</figure>

## How to make Bison work locally

### Downloading and running the project

The first step to running the project locally is to have a few
dependencies installed.

1.  [Git](https://git-scm.com/install/)

2.  [.NET 8](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) If
    you use the Windows Subsystem for Linux (WSL), install the .NET 8
    SDK inside the WSL environment.

After successfully downloading these you would need to make a copy of
our project on your local device. In your terminal window you would need
to write the command:

```
git clone https://github.com/ITU-BDSA2026-GROUP20/Bison.git
```

The next step is to navigate to the Bison.Razor directory, which
contains the local executable web application.

```
cd Bison/src/Bison.Razor
```

Once inside the directory, the application can be started using the
following command:

```
dotnet run
```

From here the program should start and you should see the local link you
can utilize to access the project locally, it should say something like:

```
Now listening on: http://localhost:5273
```

Simply paste the link inside your browser and enter. The application can
now be accessed locally through the browser. Changes to the source code
can be tested by restarting the application after saving. Although you
will still not be able to use the GitHub authentication yet, for that
you would need to configure the GitHub OAuth.

### Configuring GitHub OAuth

If you want to use GitHub authentication when running Bison locally, you
must configure your GitHub OAuth variables.

In our project, we have an OAuth app for local use. We use this to test
our program's GitHub authentication locally so we don't interfere with
the public web app. To utilize this, in the project you would want to
run:

```
dotnet user-secrets set "github:clientid" "CLIENT_ID"
dotnet user-secrets set "github:clientsecret" "CLIENT_SECRET"
```

`"CLIENT_ID"` and `"CLIENT_SECRET"` are the id and secret from the local
OAuth apps. You would need to fetch both of these variables from the
project's [Local OAuth
application](https://github.com/organizations/ITU-BDSA2026-GROUP20/settings/applications/4015607)

## How to run test suite locally

To run the tests locally in our Bison application, we have the following
prerequisites: the .NET 8 SDK and PowerShell (pwsh). PowerShell is only
needed once, to install the browser used by the end-to-end tests. Run
the following commands from the root of the repository.

1.  Run

    ```
    dotnet build
    ```

2.  Install Playwright:

    ```
    pwsh test/Bison.PlaywrightTests/bin/Debug/net8.0/playwright.ps1 install chromium
    ```

    Note: If you are on Linux, add `--with-deps` to also install the
    system libraries Chromium needs:

    ```
    pwsh test/Bison.PlaywrightTests/bin/Debug/net8.0/playwright.ps1 install --with-deps chromium
    ```

3.  Run

    ```
    dotnet test
    ```

You do not need to start the application or set up a database first. The
tests create everything they need themselves and clean up afterwards.
All tests should pass.

We have two test suites in our program. The architecture of these suites
are shown in the figure below:

<figure>
<img src="./Bilag/Bison Test Suite.png" />
<figcaption>UML diagram of test suites. This diagram illustrates how our
Bison application test suites are structured.</figcaption>
</figure>

**Bison.Razor.Tests**  
Bison.Razor.Tests is our xUnit test suite and contains unit tests and
integration tests. The UML diagram above shows which test classes are
unit tests and which are integration tests. The unit tests check small
pieces of logic on their own, such as the taxon hierarchy, timestamp
conversion, which usernames are allowed and more. The integration tests
check that our services and repositories work with a database. They do
this with a fresh in-memory SQLite database for each test, provided by
the helper class InMemoryDb. We chose this approach so that the tests
never touch our real database, but use a temporary one that works the
same way. They cover things such as the timelines and pagination, the
'Forget me' feature and more.

**Bison.PlaywrightTests**  
Bison.PlaywrightTests is our end-to-end test suite. It's written with
NUnit and Playwright. The helper class 'BisonServer' starts the real
application with its own temporary database, and the tests use it
through a headless browser, like a real user would. The UI tests check
what users can see and do when logged in and logged out. The end-to-end
tests check that observations, comments, proposals, usernames and
'Forget me' end up correctly in the database. The security tests check
that user content is never run as code (XSS), and the accessibility
tests scan our main pages with axe. Axe is a tool that finds
accessibility problems such as missing labels or too little contrast in
the UI. One thing worth mentioning is that logging in with GitHub is not
covered by our tests, since it requires a real GitHub account and
connection to GitHub's servers. All other login tests use email and
password.

# Ethics

## License

We chose the MIT license for Bison because it allows others to use,
modify and distribute the software, provided that the original copyright
and license notices are retained. The license is included in the LICENSE
file in the root of our repository.

## LLMs, ChatGPT, CoPilot, and others

### Usage

Throughout the project we have used different LLMs to assist in the
process of the project. Many times the different LLMs have been used as
sparring partners, either to rework an idea, get feedback or to assist
in explaining relevant topics and code-snippets. Whenever an LLM has had
code directly written into the project, it has been co-authored. All
code that has been written by an LLM has been understood, reviewed and
modified by the person using the LLM. This ensures code that we can
justify and understand completely.

### Ethics

We have only resorted to using LLMs when we felt stuck or overwhelmed
more than the reasonable amount. This ensures that we kept the mentality
of learning as the first priority. It is important to us that within the
group, transparency was held at the utmost importance to prioritize that
the group members had similar expectations to LLM usage.

### Specifications

When resorting to usage of LLMs, the following had been used. Claude has
been used both in the terminal as Claude Code, and also as consulting
through the claude.ai web interface.

ChatGPT has been used through their website chatgpt.com and has been
co-authored as "myassistantChatGPT" which was later discovered to have
been the wrong ChatGPT Github account.

Codex has been used through the terminal for consulting, code review and
likewise interactions.

### Policy

The group had made a clear agreement about the usage of the LLMs. It is
crucial that all information coming from the LLM was directly cross
checked with verified sources. Furthermore it was important that the use
of the LLM did not disrupt the learning experience.

With these rules in place it was up to each individual how much AI
generated code was written, as well as how much AI was used for
consulting and with a learning outcome in mind. We found all group
members to have more usage towards the end of the project as the
codebase was growing.
