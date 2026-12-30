"""Проверка профилей агентов, маршрутов, навыков, шаблонов и рабочего плана."""

import argparse
import json
from pathlib import Path
import re
import tomllib

from validate_plan import check_plan_files, markdown_lines, markdown_sections, project_path, read_text


WORKFLOW = ".codex/agent-system/WORKFLOW.md"
ROUTES = {
    "Продуктовые требования": "`game_designer`",
    "Макет": "`ux_ui_designer`",
    "Новый владелец состояния": "`software_architect` до реализации",
    "Правка кода": "`unity_developer` → `code_reviewer`",
    "Приёмка": "`qa_engineer` после реализации и ревью",
    "Документация систем": "`technical_writer`",
    "Техническое ревью": "`code_reviewer`",
}
MODEL_HEADER = ("Работа", "`model`", "`reasoning_effort`")
MODEL_CHOICES = {
    "Главный чат": ("gpt-6.3-astra", "high"),
    "Поиск по коду и документации, простая сверка или повтор известной проверки": ("gpt-6.2-sol", "medium"),
    "Обычная разработка, диагностика, тесты, перенос утверждённого макета и штатное ревью": ("gpt-6.2-sol", "high"),
    "Сложная реализация или диагностика, критическое независимое ревью": ("gpt-6.2-sol", "xhigh"),
    "Субагент для конкретного открытого вопроса с существенным последствием ошибки": ("gpt-6.3-astra", "high"),
}
ROLE = re.compile(r"`([^`]+)`")
REQUIRED_PROFILES = {role for route in ROUTES.values() for role in ROLE.findall(route)}
SKILL_NAME = r"[a-z0-9]+(?:-[a-z0-9]+)*"
SKILL_LINK = re.compile(
    rf"(?<![\w./\\:%-])\.agents/skills/({SKILL_NAME})/SKILL\.md(?![\w/\\%#-]|\.[\w.])"
)
TABLE_DIVIDER = re.compile(r":?-{3,}:?")
SKILL_FIELDS = {"name", "description"}
BARE_INDICATORS = tuple("'[]{},&*!>|#%@`")
BARE_NON_TEXT = re.compile(
    r"~|null|true|false|[+-]?(?:0o[0-7]+|0x[0-9a-f]+|"
    r"(?:[0-9]+\.?[0-9]*|\.[0-9]+)(?:e[+-]?[0-9]+)?|\.inf|\.nan)",
    re.I,
)


def scalar(text):
    """Читает однострочный скаляр из поддерживаемого поднабора YAML 1.2."""
    if not text.startswith((" ", "\t")):
        raise ValueError("после имени поля нужен пробел")
    value = text.strip()
    if value.startswith('"'):
        decoded, end = json.JSONDecoder().raw_decode(value)
        if value[end:] and not re.fullmatch(r"[ \t]+#.*", value[end:]):
            raise ValueError("после значения допустим только комментарий")
        if "\r" in decoded or "\n" in decoded:
            raise ValueError("нужно однострочное текстовое значение")
        return decoded
    if quoted := re.fullmatch(r"'((?:[^']|'')*)'(?:[ \t]+#.*)?", value):
        return quoted[1].replace("''", "'")
    value = re.split(r"\s+#", value, maxsplit=1)[0]
    if (value.startswith(BARE_INDICATORS)
            or re.search(r"(?:^[-?]|:)(?:[ \t]|$)", value)
            or BARE_NON_TEXT.fullmatch(value)):
        raise ValueError("нужно однострочное текстовое значение")
    return value


def check_skill_header(text, name, path, errors):
    lines = text.splitlines()
    if not lines or lines[0].rstrip() != "---":
        errors.append(f"{path}: ожидается шапка между строками «---»")
        return
    end = next((index for index in range(1, len(lines)) if lines[index].rstrip() == "---"), None)
    if end is None:
        errors.append(f"{path}: шапка должна завершаться строкой «---»")
        return
    metadata = {}
    key = ""
    for line in lines[1:end]:
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        if line[0].isspace():
            if key in SKILL_FIELDS:
                errors.append(f"{path}: поле {key} должно занимать одну строку")
            continue
        key, separator, value = line.partition(":")
        if not separator or key not in SKILL_FIELDS:
            continue
        if key in metadata:
            errors.append(f"{path}: поле {key} указано повторно")
            continue
        try:
            metadata[key] = scalar(value)
        except ValueError:
            metadata[key] = ""
    if metadata.get("name") != name or len(name) > 64 or not re.fullmatch(SKILL_NAME, name):
        errors.append(f"{path}: name должен совпадать с именем папки и быть допустимым именем навыка")
    if not metadata.get("description", "").strip():
        errors.append(f"{path}: требуется однострочное текстовое поле description")


def check_skills(root, errors):
    skills = set()
    try:
        folder = project_path(root, ".agents/skills")
        entries = sorted(folder.iterdir())
    except (OSError, ValueError) as exc:
        errors.append(f".agents/skills: {exc}")
        return skills
    for entry in entries:
        if entry.name.startswith("."):
            continue
        label = f".agents/skills/{entry.name}/SKILL.md"
        try:
            skill = project_path(folder, entry.name)
            if not skill.is_dir():
                continue
            files = {item.name for item in skill.iterdir()}
            if "SKILL.md" not in files:
                errors.append(f"Нет файла {label}")
                continue
            manifest = project_path(folder, f"{entry.name}/SKILL.md")
            content = manifest.read_text(encoding="utf-8-sig")
        except (OSError, ValueError) as exc:
            errors.append(f"{label}: {exc}")
            continue
        skills.add(entry.name)
        check_skill_header(content, entry.name, label, errors)
    return skills


def check_profiles(root, skills, errors):
    names = set()
    try:
        folder = project_path(root, ".codex/agents")
        paths = sorted(folder.glob("*.toml"))
    except (OSError, ValueError) as exc:
        errors.append(f".codex/agents: {exc}")
        paths = []
    for path in paths:
        label = f".codex/agents/{path.name}"
        try:
            with project_path(folder, path.name).open(encoding="utf-8-sig") as stream:
                profile = tomllib.loads(stream.read())
        except (OSError, ValueError) as exc:
            errors.append(f"{label}: {exc}")
            continue
        if profile.get("name") != path.stem:
            errors.append(f"{label}: name должен совпадать с именем файла")
        else:
            names.add(path.stem)
        for key in ("description", "developer_instructions"):
            value = profile.get(key)
            if not isinstance(value, str) or not value.strip():
                errors.append(f"{label}: требуется текстовое поле {key}")
        instructions = profile.get("developer_instructions")
        if not isinstance(instructions, str) or not instructions.strip():
            continue
        links = set(SKILL_LINK.findall(instructions))
        if not links:
            errors.append(f"{label}: укажите путь .agents/skills/<name>/SKILL.md")
        for name in sorted(links - skills):
            errors.append(f"{label}: нет доступного файла .agents/skills/{name}/SKILL.md")
    for name in sorted(REQUIRED_PROFILES - names):
        errors.append(f"Нет обязательного профиля {name}")
    return names


def workflow_table(text, section, columns, data_size, shape, errors):
    sections = [body for title, body in markdown_sections(list(markdown_lines(text)))
                if title == section]
    if len(sections) != 1:
        errors.append(f"{WORKFLOW}: нужен один раздел «## {section}»")
        return None
    table_lines = [(index, line) for index, line in enumerate(sections[0])
                   if line.lstrip().startswith("|")]
    table_size = data_size + 2
    if len(table_lines) != table_size or table_lines[-1][0] - table_lines[0][0] + 1 != table_size:
        errors.append(f"{WORKFLOW}: в разделе «{section}» нужна одна {shape}")
        return None
    row_pattern = re.compile(r" {0,3}\|" + r"([^|\t]+)\|" * columns + r" *")
    rows = [row_pattern.fullmatch(line) for _, line in table_lines]
    if not all(rows):
        size = "два столбца" if columns == 2 else "три столбца"
        errors.append(f"{WORKFLOW}: в разделе «{section}» нужны {size}, до трёх начальных пробелов и без табуляции")
        return None
    header, divider, *data = [tuple(cell.strip() for cell in row.groups()) for row in rows]
    if not all(header) or not all(TABLE_DIVIDER.fullmatch(cell) for cell in divider):
        errors.append(f"{WORKFLOW}: у таблицы «{section}» нужен заголовок и разделитель")
        return None
    return header, data


def check_routes(text, profiles, errors):
    table = workflow_table(text, "Маршруты", 2, len(ROUTES),
                           "таблица с заголовком и семью строками", errors)
    if table is None:
        return
    _, data = table
    for topic, instructions in data:
        missing = set(ROLE.findall(instructions)) - profiles
        if missing:
            errors.append(f"{WORKFLOW}: «{topic}»: нет профиля {', '.join(sorted(missing))}")

    for marker, required in ROUTES.items():
        pattern = rf"{re.escape(marker)}\b"
        matches = [" ".join(instructions.split()) for topic, instructions in data
                   if re.match(pattern, topic, flags=re.I)]
        if matches != [required]:
            errors.append(f"{WORKFLOW}: нужен один маршрут «{marker}» → {required}")


def check_model_choices(text, errors):
    table = workflow_table(text, "Выбор модели", 3, len(MODEL_CHOICES),
                           "таблица с заголовком и пятью строками", errors)
    if table is None:
        return
    header, data = table
    if header != MODEL_HEADER:
        errors.append(f"{WORKFLOW}: «Выбор модели»: нужны столбцы {' | '.join(MODEL_HEADER)}")
    for topic, (model, effort) in MODEL_CHOICES.items():
        matches = [(name, level) for label, name, level in data if label == topic]
        if matches != [(f"`{model}`", f"`{effort}`")]:
            errors.append(f"{WORKFLOW}: «Выбор модели»: для «{topic}» нужна одна пара `{model}` | `{effort}`")


def validate(root, *, plan_mode=None):
    errors = []
    for name in ("PROJECT.md", "agent-task.md"):
        template = f".codex/agent-system/templates/{name}"
        content = read_text(root, template, errors)
        if content is not None and not content.strip():
            errors.append(f"{template}: шаблон пуст")
    skills = check_skills(root, errors)
    profiles = check_profiles(root, skills, errors)
    workflow = read_text(root, WORKFLOW, errors)
    if workflow is not None:
        check_routes(workflow, profiles, errors)
        check_model_choices(workflow, errors)
    check_plan_files(root, plan_mode, errors)
    return errors


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument("--require-plan", dest="plan_mode", action="store_const", const="require-plan",
                       help="потребовать действующий work/PLAN.md")
    modes.add_argument("--close-plan", dest="plan_mode", action="store_const", const="close-plan",
                       help="проверить готовность действующего плана к закрытию")
    modes.add_argument("--closed-plan", dest="plan_mode", action="store_const", const="closed-plan",
                       help="проверить снимок плана в HEAD^ и передачу в HEAD")
    args = parser.parse_args()
    errors = validate(Path(__file__).resolve().parents[1], plan_mode=args.plan_mode)
    if errors:
        parser.exit(1, "\n".join(errors) + "\n")
    print("Проверены профили, маршруты, выбор моделей, навыки, шаблоны и рабочие планы.")


if __name__ == "__main__":
    main()
