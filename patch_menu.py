import sys

def patch_app_js():
    file_path = "c:\\Users\\Azra\\YerBulGo\\Yerbul.Web\\wwwroot\\js\\app.js"
    with open(file_path, "r", encoding="utf-8") as f:
        content = f.read()

    menu_js_path = "c:\\Users\\Azra\\YerBulGo\\scratch_menu.js"
    with open(menu_js_path, "r", encoding="utf-8") as f:
        menu_content = f.read()

    # Append to the end
    if "async function renderMenu" not in content:
        content += "\n\n" + menu_content

    with open(file_path, "w", encoding="utf-8") as f:
        f.write(content)
    print("app.js patched successfully.")

if __name__ == "__main__":
    patch_app_js()
