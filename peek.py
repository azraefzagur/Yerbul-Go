import json
import ast

with open(r"C:\Users\Azra\.gemini\antigravity-ide\brain\ed3578ac-8a13-443b-8684-e41a1002f8fe\.system_generated\logs\transcript.jsonl", "r", encoding="utf-8") as f:
    lines = f.readlines()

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
                        idx = obj["step_index"]
                        if idx > 900:
                            print(f"\n--- STEP {idx} ---")
                            print("REPLACEMENT:", args.get("ReplacementContent")[:200])
    except Exception as e:
        pass
