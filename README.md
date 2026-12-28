# TrainAlgs

## General Info
**TrainAlgs** is website with coding problems. It is distinguished by its appearance and functionality. In the future, the site will support multiple programming languages, contests, detailed user statistics, algorithm wiki, blog, forum, rankings and so on!

<details>
  <summary>📸 Screenshots</summary>
  <div align="center">
    <img src="./Screenshots/Home.png" alt="Home page"/>
    <img src="./Screenshots/Tasks.png" alt="Task list"/>
    <img src="./Screenshots/TaskDetails.png" alt="Problem statement"/>
    <img src="./Screenshots/SubmittingSolution.png" alt="Submitting a C# solution and running it on own data"/>
    <img src="./Screenshots/SolutionDetails.png" alt="Result of every test"/>
    <img src="./Screenshots/Solutions.png" alt="List of solutions, dark theme"/>
    <img src="./Screenshots/Competition.png" alt="A running competition"/>
    <img src="./Screenshots/Ranking.png" alt="Ranking of a finished competition"/>
    <img src="./Screenshots/Duel.png" alt="Two trains racing in a duel"/>
    <img src="./Screenshots/Map.png" alt="Map of topics"/>
    <img src="./Screenshots/TaskAdding.png" alt="Adding a task"/>
    <img src="./Screenshots/UserDetails.png" alt="User profile"/>
  </div>
</details>


## Tech stack
![.Net](https://img.shields.io/badge/ASP.NET-5C2D91?style=for-the-badge&logo=.net&logoColor=white)
![Angular](https://img.shields.io/badge/angular-%23DD0031.svg?style=for-the-badge&logo=angular&logoColor=white)
![SQLite](https://img.shields.io/badge/sqlite-%2307405e.svg?style=for-the-badge&logo=sqlite&logoColor=white)
![Tailwind](https://img.shields.io/badge/tailwind-%2338B2AC.svg?style=for-the-badge&logo=tailwind-css&logoColor=white)

![C#](https://img.shields.io/badge/c%23-%23239120.svg?style=for-the-badge&logo=c-sharp&logoColor=white)
![HTML5](https://img.shields.io/badge/html5-%23E34F26.svg?style=for-the-badge&logo=html5&logoColor=white)
![SCSS](https://img.shields.io/badge/scss-%231572B6.svg?style=for-the-badge&logo=css3&logoColor=white)
![TypeScript](https://img.shields.io/badge/typescript-%23007ACC.svg?style=for-the-badge&logo=typescript&logoColor=white)

## Running locally
You need the .NET 10 SDK, Node.js and Docker.

```sh
docker compose up -d                                      # RabbitMQ (http://localhost:15672, guest/guest) and Mailpit
docker build -t trainalgs-runner JudgeAPI/Runner          # sandbox image submissions run in (C++, C#, Python)
dotnet run --project API --launch-profile API             # https://localhost:7184
dotnet run --project JudgeAPI                             # judge, start several to judge faster
cd client && npm install && npm start                     # http://localhost:4200
```

The API saves each submission as pending and puts it on the `solutions.pending` queue. A judge runs every test in its own container (no network, read-only, limited CPU, memory and processes) and answers on `solutions.results`. The browser hears about it through SignalR.

In development every email (password reset, address confirmation) lands in Mailpit at http://localhost:8025. Outside it set `ClientUrl` and `Smtp:Host`, `Port`, `User`, `Password` and `From` for the API.

The key that signs people in is made on the first start and kept in `API/token.key`, which git ignores. To set your own, put at least 64 random characters in the `TRAINALGS_TOKEN_KEY` environment variable.

Judge settings: `MaxParallelRuns` (default: half the cores) and `RunnerImage`. Outside development set `ConnectionStrings:RabbitMq` for both apps.

To make yourself an admin, sign up and start the API with `AdminUsername` set to your username, for example `dotnet run --project API --launch-profile API -- --AdminUsername=ann`. Then sign in again. Admins choose moderators, and moderators let new tasks in.

Tests: `dotnet test` (sandbox tests are skipped if the runner image isn't built).

## Putting it online
You need a Linux server with Docker, ports 80 and 443 open and a domain that points at it.

```sh
cp .env.example .env                                      # fill in the domain, token key, Docker group and mail settings
docker compose -f compose.prod.yml up -d --build
```

The API serves the client too, and Caddy in front of it takes care of HTTPS. To become the admin, sign up on the site, put your username in `ADMIN_USERNAME`, run `docker compose -f compose.prod.yml up -d --force-recreate api` and sign in again. To update the site, run `git pull` and the second command above.

Everything worth keeping is in the `trainalgs-prod_data` volume. The API doesn't start when the database can't be updated; `docker compose -f compose.prod.yml logs api` says why. The judge controls the server's Docker, so don't keep other important things on that server.

## Team
<table>
  <tr>
    <td align="center"><a href="https://github.com/InfoTCube"><img src="https://avatars.githubusercontent.com/u/59064153?v=4?s=100" width="100px;" alt=""/><br /><sub><b>Tymoteusz Marzec</b></sub></a><br /><sub><b>Founder & Fullstack dev</b></sub></br><a href="https://github.com/InfoTCube/TrainAlgs/commits?author=InfoTCube" title="Code">💻</a></td>
  </tr>
</table>

If you are interested in collaboration please contact me via discord or email:
</br>
Discord: <a href="https://discord.com/users/671790729676324867">Info Cube#6039</a>
</br>
Mail: <a href="mailto:tymoteusz.marzec.dev@gmail.com">tymoteusz.marzec.dev@gmail.com</a>
