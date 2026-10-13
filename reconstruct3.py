import json
import os

appjs_path = r"c:\Users\Azra\YerBulGo\Yerbul.Web\wwwroot\js\app.js"
os.system(f"git checkout {appjs_path}")

with open(r"C:\Users\Azra\.gemini\antigravity-ide\brain\ed3578ac-8a13-443b-8684-e41a1002f8fe\.system_generated\logs\transcript.jsonl", "r", encoding="utf-8") as f:
    lines = f.readlines()

edits = []
for line in lines:
    try:
        obj = json.loads(line)
        if obj.get("type") == "PLANNER_RESPONSE":
            tools = obj.get("tool_calls", [])
            for t in tools:
                if t["name"] in ["replace_file_content", "multi_replace_file_content"]:
                    args = t["args"]
                    target = args.get("TargetFile", "")
                    if "app.js" in target:
                        edits.append((obj["step_index"], t["name"], args))
    except Exception as e:
        pass

edits = [e for e in edits if e[0] <= 1016]

with open(appjs_path, "r", encoding="utf-8") as f:
    content = f.read().replace("\r\n", "\n")

for step, name, args in edits:
    print(f"Applying step {step}: {name}")
    if name == "replace_file_content":
        target = args.get("TargetContent", "").replace("\r\n", "\n")
        repl = args.get("ReplacementContent", "").replace("\r\n", "\n")
        if target in content:
            content = content.replace(target, repl)
            print("  Success")
        else:
            print("  FAILED to find target")
    elif name == "multi_replace_file_content":
        chunks = args.get("ReplacementChunks", [])
        if isinstance(chunks, str):
            chunks = json.loads(chunks)
        for i, chunk in enumerate(chunks):
            target = chunk.get("TargetContent", "").replace("\r\n", "\n")
            repl = chunk.get("ReplacementContent", "").replace("\r\n", "\n")
            if target in content:
                content = content.replace(target, repl)
                print(f"  Chunk {i} Success")
            else:
                print(f"  Chunk {i} FAILED to find target")

with open(appjs_path, "w", encoding="utf-8") as f:
    f.write(content)
print("Done reconstructing app.js")
