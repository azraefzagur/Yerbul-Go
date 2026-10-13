import json

transcript_path = r"c:\Users\Azra\.gemini\antigravity-ide\brain\ed3578ac-8a13-443b-8684-e41a1002f8fe\.system_generated\logs\transcript_full.jsonl"
out = open(r"c:\Users\Azra\YerBulGo\replaces.txt", "w", encoding="utf-8")

with open(transcript_path, "r", encoding="utf-8") as f:
    for line in f:
        try:
            data = json.loads(line)
            if data.get("type") == "PLANNER_RESPONSE":
                for call in data.get("tool_calls", []):
                    args = call.get("arguments", {})
                    target_file = args.get("TargetFile", "")
                    if "app.js" in target_file:
                        name = call.get("name", "")
                        if "replace_file_content" in name:
                            if "multi" in name:
                                out.write("MULTI_REPLACE\n")
                                for c in args.get("ReplacementChunks", []):
                                    out.write("TARGET:\n" + c["TargetContent"] + "\n")
                                    out.write("REPLACEMENT:\n" + c["ReplacementContent"] + "\n")
                                    out.write("-" * 50 + "\n")
                            else:
                                out.write("REPLACE\n")
                                out.write("TARGET:\n" + args["TargetContent"] + "\n")
                                out.write("REPLACEMENT:\n" + args["ReplacementContent"] + "\n")
                                out.write("-" * 50 + "\n")
        except Exception:
            pass

out.close()
