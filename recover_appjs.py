import json
import sys

transcript_path = r"c:\Users\Azra\.gemini\antigravity-ide\brain\ed3578ac-8a13-443b-8684-e41a1002f8fe\.system_generated\logs\transcript_full.jsonl"
appjs_path = r"c:\Users\Azra\YerBulGo\Yerbul.Web\wwwroot\js\app.js"

with open(appjs_path, "r", encoding="utf-8") as f:
    content = f.read()

def apply_replace(target, replacement):
    global content
    # Convert windows line endings to match whatever is in content
    target_unix = target.replace("\r\n", "\n")
    target_win = target_unix.replace("\n", "\r\n")
    
    if target_unix in content:
        content = content.replace(target_unix, replacement.replace("\r\n", "\n"))
        print("Applied a replacement successfully (unix).")
    elif target_win in content:
        content = content.replace(target_win, replacement.replace("\n", "\r\n"))
        print("Applied a replacement successfully (win).")
    else:
        print("COULD NOT FIND TARGET IN CONTENT.")

with open(transcript_path, "r", encoding="utf-8") as f:
    for line in f:
        try:
            data = json.loads(line)
            if data.get("type") == "PLANNER_RESPONSE":
                calls = data.get("tool_calls", [])
                for call in calls:
                    args = call.get("arguments", {})
                    if "TargetFile" in args and "app.js" in args["TargetFile"]:
                        if call.get("name") == "default_api:replace_file_content":
                            print("Found replace_file_content")
                            apply_replace(args["TargetContent"], args["ReplacementContent"])
                        elif call.get("name") == "default_api:multi_replace_file_content":
                            print("Found multi_replace_file_content")
                            for chunk in args.get("ReplacementChunks", []):
                                apply_replace(chunk["TargetContent"], chunk["ReplacementContent"])
        except Exception as e:
            pass

with open(appjs_path, "w", encoding="utf-8") as f:
    f.write(content)

print("Recovery done.")
