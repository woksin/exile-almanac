# Asking on the page

The **Ask your almanac** page at `/ask` can answer questions with a model you run or choose. It is off until you set one up. To connect an assistant such as Claude Desktop instead, see [mcp.md](mcp.md).

## Set it up

You need a program that speaks the OpenAI chat API, and a model in it that can call tools. Two that run on your own machine:

| Program | Address |
| --- | --- |
| [Ollama](https://docs.ollama.com/openai) | `http://localhost:11434/v1` |
| [LM Studio](https://lmstudio.ai/docs/developer/openai-compat) | `http://localhost:1234/v1` |

Set these before you start the almanac:

| Setting | From source | Docker Compose |
| --- | --- | --- |
| Address (`Ask:Endpoint`) | `Ask__Endpoint` | `ASK_ENDPOINT` |
| Model name (`Ask:Model`) | `Ask__Model` | `ASK_MODEL` |
| Key, if it needs one (`Ask:Key`) | `Ask__Key` | `ASK_KEY` |

With Docker, `localhost` is the container itself. Write `host.docker.internal` to reach a program on your machine, for example `http://host.docker.internal:11434/v1`. On Linux that program must also listen on more than loopback (for Ollama, `OLLAMA_HOST`); keep your firewall in mind when you change that.

If answers ignore what was looked up, the model may have too little room for the figures. Give it a larger context in its own program.

Keep a key in the environment, or in a `.env` file you do not share. The almanac never shows, logs, records or exports it, and has nowhere to type it in.

## Where your question goes

To the address you set, and nowhere else. The page names it. It says that this stays on your machine only when the address is loopback or `host.docker.internal`. Two things it cannot be sure of: a program on your machine may pass questions on (Ollama does for its [cloud models](https://docs.ollama.com/cloud), and the page warns when the name ends in `cloud`), and whoever runs an address elsewhere may keep what it receives.

The model gets your question, a short instruction, and the results of the queries it asks for. Those can hold character names, notes and items.

## What it can do

- It has the same read-only queries as the [outside assistant](mcp.md), and no command. Text in the log, in notes and on items is treated as data, and since every tool only reads, a trick in such text cannot change anything.
- For one question it gets at most 6 rounds and 20 queries, 16,000 characters from one query and 60,000 in all, and 5 minutes. **Stop** ends it sooner.
- Under the answer are the queries it used, each with a link to the page that shows the figures. If it used none, the page says that the answer is not from the almanac.
- The words are the model's and can be wrong, also when it looked things up.
- Each question stands alone. The question and answer are only on the page: nothing is recorded, and they are gone when you leave.

Only the almanac's own page can ask. A website you have open elsewhere is turned away.

## How it is built

[Microsoft.Extensions.AI](https://learn.microsoft.com/dotnet/ai/microsoft-extensions-ai) runs the rounds and talks to the address; `ExileAlmanac.Mcp/AlmanacTools.cs` supplies the queries to both the page and the MCP server. `Cratis.AI` was considered: it keeps providers, pools and conversations as events and brings MongoDB, Docker and Kubernetes clients, while this feature records nothing and has a single address. `Cratis.Arc.Mcp` publishes Arc's queries as an MCP server and does not call a model.
