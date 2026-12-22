# Lume playtest
A small web page where friends talk to Lume, the AI of the game. Every message is stored with the topic the model picked, the reply, the player's rating, and whether they agreed to publication (`share`). Only publish messages with `share` true, after checking them for personal details.

- `server.py`: page, chat API and storage. `lume_conversation.py`: Python port of the game's C# conversation code.
- `model/`: trimmed 8-bit version of paraphrase-multilingual-MiniLM-L12-v2 (sentence-transformers, Apache 2.0) plus the layer trained for Lume.
- Run locally: `pip install -r requirements.txt`, then `DATABASE_URL=postgresql://... python server.py`.
- `render.yaml` creates the free Render service and database. The free database expires 30 days after it is created, so export the messages first.

Trained with data from OpenAssistant oasst2 and Aya Dataset (Apache 2.0), Tatoeba (tatoeba.org, CC BY 2.0 FR) and WildChat-1M (Allen Institute for AI, ODC-BY).
