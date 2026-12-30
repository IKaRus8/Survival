"""Проверка рабочего плана, навигации по планам и передачи записей."""

import os
import posixpath
import re
import subprocess
from functools import partial
from pathlib import PurePosixPath
from urllib.parse import unquote, urlsplit


PLAN = "work/PLAN.md"
INDEX = "work/README.md"
TEMPLATE = ".codex/agent-system/templates/PLAN.md"
BACKLOG_TASKS = PurePosixPath("backlog/tasks")
BACKLOG_ID = re.compile(r"SURV-[1-9][0-9]*")
DONE_DETAIL_SECTIONS = (
    "Description", "Acceptance Criteria", "Implementation Plan", "Implementation Notes", "Definition of Done",
)
PULL_REQUEST = r"https://github\.com/IKaRus8/Survival/pull/[1-9][0-9]*"
SUMMARY_PR = re.compile(
    rf"\[[^\]\n]*\]\(\s*<?(?P<link>{PULL_REQUEST})>?(?:[ \t]+\"[^\"\n]*\")?[ \t]*\)"
    rf"|(?<![^\s(<])(?P<bare>{PULL_REQUEST})(?=$|[\s)>]|[.,;!?](?=\s|$))"
)
SUMMARY_PR_LABEL = re.compile(r"\b(?:ссылка на\s+)?(?:PR|pull request)\b(?:\s*#\s*[0-9]+)?", re.I)
JOURNALS = ("QUESTIONS.md", "TASK-CANDIDATES.md", "NOTES.md")
PLAN_SECTIONS = (
    "Состояние", "Задача", "Preflight", "Решение до кода", "Шаги",
    "Решения", "Вопросы и находки", "Изменения плана", "Проверки", "Передача",
)
STEP = r"P[1-9][0-9]*"
STEP_ROW = rf"- \[(?P<done> |x)\]\s+(?P<id>{STEP})"
DECISION_ROW = r"- (?P<id>D[1-9][0-9]*)"
FINDING_ROW = r"- (?P<id>[QF][1-9][0-9]*)"
NOTE = r"N-[0-9]{3,}"
PLAN_FILE = re.compile(r"PLAN(?:-[^/]+)?\.md")
GIT_REPOSITORY_ENV = {
    "GIT_DIR", "GIT_COMMON_DIR", "GIT_WORK_TREE", "GIT_NAMESPACE",
    "GIT_INDEX_FILE", "GIT_OBJECT_DIRECTORY", "GIT_ALTERNATE_OBJECT_DIRECTORIES",
    "GIT_LITERAL_PATHSPECS", "GIT_NOGLOB_PATHSPECS", "GIT_GLOB_PATHSPECS", "GIT_ICASE_PATHSPECS",
}
EMPTY = "—"
PLACEHOLDER = re.compile(r"<[^<>:/]+>|\.{2,}|…|(?:TODO|TBD)(?:\s*:.*)?|заполнить", re.I)
ANGLE_PLACEHOLDER = re.compile(r"(?<![\w`])<[^\W_][\w -]*>(?!`)")
HEADING = re.compile(r"^(#{1,6})[ \t]+(.+?)\s*$")
FENCE = re.compile(r"^ {0,3}(`{3,}|~{3,})(.*)$")
LINK = re.compile(r"\]\(\s*(?:<([^>]+)>|([^\s)]+))(?:\s+[^)]*)?\)")


def has_text(value):
    plain = value.strip(" \t`")
    return bool(re.search(r"[^\W_]", plain)) and not (
        PLACEHOLDER.fullmatch(plain) or ANGLE_PLACEHOLDER.search(value)
    )


def markdown_lines(text, *, keep_code=False):
    """Удаляет комментарии и при необходимости сохраняет код с отступом."""
    text = re.sub(r"<!--.*?(?:-->|$)", "", text, flags=re.S)
    fence = ""
    for line in text.splitlines():
        match = FENCE.fullmatch(line)
        if match and not fence:
            fence = match[1]
        elif match and match[1].startswith(fence) and not match[2].strip():
            fence = ""
        elif not fence:
            yield line
        elif keep_code:
            yield "    " + line


def markdown_sections(lines):
    headings = [
        (index, match[1], match[2])
        for index, line in enumerate(lines)
        if (match := HEADING.fullmatch(line)) and len(match[1]) <= 2
    ]
    for index, (start, level, title) in enumerate(headings):
        stop = headings[index + 1][0] if index + 1 < len(headings) else len(lines)
        if level == "##":
            yield title, lines[start + 1:stop]


def fields(lines, names, section, error):
    values = {}
    for line in filter(str.strip, lines):
        name, _, value = line.strip().partition(":")
        if name not in names or name in values:
            error(f"{section}: лишняя или повторная строка {line}")
        else:
            values[name] = value.strip()
    for name in names:
        if name not in values or not values[name]:
            error(f"{section}: требуется значение «{name}»")
        elif name not in ("Статус", "Сейчас") and not has_text(values[name]):
            error(f"{section}: заполните «{name}»")
    return values


def rows(lines, key, columns, section, error):
    ids = set()
    for line in filter(str.strip, lines):
        head, *values = (cell.strip() for cell in line.split("|"))
        match = re.fullmatch(key, head)
        if len(values) != columns or not match or not all(values):
            error(f"{section}: неверная строка {line}")
            continue
        row_id = match["id"]
        if row_id in ids:
            error(f"{section}: повторяется {row_id}")
            continue
        ids.add(row_id)
        yield match, values


def check_steps(lines, checks, error):
    steps = {}
    for row, (action, criteria, evidence) in rows(
        lines, STEP_ROW, 3, "Шаги", error
    ):
        step = row["id"]
        done = row["done"] == "x"
        steps[step] = (done, action, criteria)
        if not has_text(action) or not has_text(criteria):
            error(f"{step}: нужны действие с автором и критерий приёмки")
        if evidence == EMPTY and not done:
            continue
        points_to_checks = re.fullmatch(
            r"(?:см\.?\s+)?(?:`?## Проверки`?|«Проверки»|\[Проверки\]\(#проверки\))",
            evidence,
            re.I,
        )
        if not has_text(evidence) or (points_to_checks and not checks):
            error(f"{step}: укажите фактический итог или заполните «Проверки»")
    if not steps:
        error("Шаги: нужен хотя бы один шаг")
    return steps


def check_decisions(lines, closing, error):
    for row, (author, choice, reason, status) in rows(
        lines, DECISION_ROW, 4, "Решения", error
    ):
        decision = row["id"]
        if author not in ("пользователь", "агент", "правило"):
            error(f"{decision}: допустимый автор — «пользователь», «агент» или «правило»")
        if not has_text(choice) or not has_text(reason):
            error(f"{decision}: нужны выбор и основание")
        if status not in ("сообщено", "ожидает"):
            error(f"{decision}: ожидается «сообщено» или «ожидает»")
        elif closing and status != "сообщено":
            error(f"{decision}: до закрытия сообщите о решении")


def check_transfer(record, outcome, task, journals, error):
    targets = JOURNALS[:1] if record.startswith("Q") else JOURNALS[1:]
    filename, separator, note = outcome.partition("#")
    if filename not in targets or not separator or not re.fullmatch(NOTE, note):
        error(f"{record}: адрес передачи должен иметь вид {' или '.join(targets)}#N-123")
        return

    entries = []
    for name, text in journals.items():
        for heading, body in markdown_sections(list(markdown_lines(text))):
            if re.fullmatch(rf"{note}(?: — \S.*)?", heading):
                entries.append((name, body))
    if len(entries) > 1:
        error(f"{record}: неоднозначный номер {note} в журналах")
    elif not entries or entries[0][0] != filename:
        error(f"{record}: нет заголовка {outcome}")
    else:
        lines = [line.strip() for line in entries[0][1]]
        if f"Источник: {task}/{record}" not in lines:
            error(f"{record}: в {outcome} требуется строка «Источник: {task}/{record}»")
        if not any(has_text(line) for line in lines
                   if not line.startswith("Источник:") and not HEADING.fullmatch(line)):
            error(f"{record}: в {outcome} нужно содержание перенесённой записи")


def check_findings(lines, pending, task, journals, closing, error):
    blocked = set()
    for row, (status, context, blockers, outcome) in rows(
        lines, FINDING_ROW, 4, "Вопросы и находки", error
    ):
        record = row["id"]
        if not has_text(context):
            error(f"{record}: нужны контекст и ответственный")
        if status == "открыто":
            if closing:
                error(f"{record}: до закрытия разберите открытую запись")
            if outcome != EMPTY:
                error(f"{record}: итог открытой записи должен быть «—»")
            if blockers != EMPTY:
                references = [part.strip() for part in blockers.split(",")]
                if len(set(references)) != len(references):
                    error(f"{record}: повторяется блокируемый шаг")
                for step in references:
                    if step not in pending:
                        error(f"{record}: блокируемый шаг {step!r} должен существовать и быть незавершён")
                    else:
                        blocked.add(step)
        elif status in ("закрыто", "передано"):
            if blockers != EMPTY:
                error(f"{record}: у {status!r} записи не должно быть блокируемых шагов")
            if status == "передано":
                check_transfer(record, outcome, task, journals, error)
            elif not has_text(outcome):
                error(f"{record}: укажите итог закрытой записи")
        else:
            error(f"{record}: ожидается «открыто», «закрыто» или «передано»")
    return blocked


def plan_document(text, error):
    lines = list(markdown_lines(text))
    title = next((line for line in lines if line.strip()), "")
    match = re.fullmatch(r"# ([\w-]+) · (.+)", title.strip())
    task = match[1] if match else ""
    if not match or not has_text(match[2]):
        error("ожидается заголовок «# ID · Название»")
    if task.upper().startswith("SURV-") and task != "SURV-01" and not BACKLOG_ID.fullmatch(task):
        error("в заголовке нужен канонический ID карточки вида SURV-2")
    sections = {}
    for name, body in markdown_sections(lines):
        if name in sections:
            error(f"повторяется раздел {name}")
        else:
            sections[name] = body
    return task, sections


def section_ids(sections, section, key):
    return {
        match["id"]
        for line in sections.get(section, [])
        if (match := re.fullmatch(key, line.partition("|")[0].strip()))
    }


def check_retained_ids(sections, previous, error):
    origin, old_sections = previous
    for section, key in (("Решения", DECISION_ROW), ("Вопросы и находки", FINDING_ROW)):
        missing = section_ids(old_sections, section, key) - section_ids(sections, section, key)
        for record in sorted(missing):
            error(f"{record}: восстановите ID записи из {origin} в разделе «{section}»")

    removed = section_ids(old_sections, "Шаги", STEP_ROW) - section_ids(sections, "Шаги", STEP_ROW)
    changes = "\n".join(sections.get("Изменения плана", []))
    mentioned = set(re.findall(rf"\b{STEP}\b", changes))
    for step in sorted(removed - mentioned):
        error(f"{step}: укажите изменение шага из {origin} в разделе «Изменения плана»")


def check_plan(text, path, journals, errors, *, closing=False, template=False, example=None,
               previous_plan=None):
    def error(message):
        errors.append(f"{path}: {message}")

    task, sections = plan_document(text, error)
    if task and previous_plan is not None:
        try:
            previous = previous_plan(task)
        except (ValueError, OSError) as exc:
            error(f"невозможно проверить сохранённую версию: {exc}")
        else:
            if previous is not None:
                check_retained_ids(sections, previous, error)
    for name in PLAN_SECTIONS:
        if name not in sections and (template or name != "Решение до кода"):
            error(f"нет раздела {name}")
    if "Решение до кода" in sections and not any(map(has_text, sections["Решение до кода"])):
        error("заполните «Решение до кода» или уберите раздел для задачи без кода")

    state = fields(sections.get("Состояние", []), ("Статус", "Сейчас", "Далее", "Ревизия"),
                   "Состояние", error)
    goal = fields(sections.get("Задача", []), ("Проблема", "Цель", "Границы", "Критерии"),
                  "Задача", error)
    preflight = {line.strip() for line in sections.get("Preflight", []) if has_text(line)}
    if not preflight:
        error("заполните Preflight")
    checks = any(map(has_text, sections.get("Проверки", [])))
    steps = check_steps(sections.get("Шаги", []), checks, error)
    check_decisions(sections.get("Решения", []), closing, error)
    pending = {step for step, (done, _, _) in steps.items() if not done}
    blocked = check_findings(sections.get("Вопросы и находки", []), pending, task,
                             journals, closing, error)
    status, current = state.get("Статус"), state.get("Сейчас")
    if status not in ("в работе", "ожидание", "готово"):
        error("Статус: ожидается «в работе», «ожидание» или «готово»")
    elif status == "готово":
        if current != EMPTY or pending:
            error("при статусе «готово» все шаги должны быть выполнены, Сейчас: —")
    elif current not in pending:
        error("Сейчас: укажите один существующий незавершённый шаг")
    elif (status == "ожидание") != (current in blocked):
        error("статус «ожидание» применяется, когда открытая запись блокирует текущий шаг")

    if closing:
        if status != "готово":
            error("до закрытия нужен статус «готово»")
        if not checks:
            error("до закрытия заполните «Проверки»")
        if not any(map(has_text, sections.get("Передача", []))):
            error("до закрытия заполните «Передача»")

    values = {field: {value} for field, value in goal.items()}
    for field in ("Далее", "Ревизия"):
        values[field] = {state[field]} if field in state else set()
    values["Preflight"] = preflight
    for section in ("Решение до кода", "Проверки", "Передача"):
        values[section] = {line.strip() for line in sections.get(section, []) if has_text(line)}
    values["действие шага"] = {action for _, action, _ in steps.values()}
    values["критерий приёмки шага"] = {criteria for _, _, criteria in steps.values()}
    if example:
        for field, entries in values.items():
            if entries & example.get(field, set()):
                error(f"«{field}»: замените текст учебного примера данными задачи")
    return values


def is_plan_path(path):
    return path.startswith("work/") and PLAN_FILE.fullmatch(PurePosixPath(path).name) is not None


def plan_links(index):
    for line in markdown_lines(index):
        for quoted, bare in LINK.findall(line):
            try:
                url = urlsplit(quoted or bare)
            except ValueError:
                continue
            if url.scheme or url.netloc:
                continue
            path = unquote(url.path)
            if path.startswith("/"):
                target = posixpath.normpath(path.lstrip("/"))
            else:
                target = posixpath.normpath(posixpath.join("work", path))
            if is_plan_path(target):
                yield target


def check_index(index, active, is_file, errors, *, closed=False):
    path = f"HEAD:{INDEX}" if closed else INDEX
    links = set(plan_links(index))
    if active and PLAN not in links:
        errors.append(f"{path}: нужна ссылка на активный {PLAN}")
    if closed and PLAN in links:
        errors.append(f"{path}: после закрытия ссылка на {PLAN} должна отсутствовать")
        links.remove(PLAN)
    for target in sorted(links):
        if not is_file(target):
            errors.append(f"{path}: ссылка указывает на отсутствующий {target}")


def project_path(root, path):
    """Возвращает путь внутри проекта с учётом символических ссылок."""
    root = root.resolve()
    try:
        resolved = (root / path).resolve()
    except RuntimeError as exc:
        raise ValueError(f"не удалось разрешить путь {path}") from exc
    if not resolved.is_relative_to(root):
        raise ValueError(f"путь выходит за пределы каталога: {path}")
    return resolved


def read_text(root, path, errors, *, optional=False):
    try:
        return project_path(root, path).read_text(encoding="utf-8-sig")
    except FileNotFoundError:
        if not optional:
            errors.append(f"Нет файла {path}")
    except (OSError, ValueError) as exc:
        errors.append(f"{path}: {exc}")
    return None


def read_git(root, *args, missing_status=None):
    result = subprocess.run(
        ["git", *args], cwd=root, capture_output=True, check=False,
        env={key: value for key, value in os.environ.items() if key.upper() not in GIT_REPOSITORY_ENV},
    )
    if result.returncode == missing_status and not result.stderr:
        return None
    if result.returncode:
        detail = result.stderr.decode("utf-8", errors="replace").strip()
        raise ValueError(f"git {' '.join(args)}: {detail}")
    return result.stdout.decode("utf-8-sig")


def read_saved_plan(root, revision, task, *, label=None):
    if not (root / ".git").exists():
        return None
    commit = read_git(root, "rev-parse", "--verify", "--quiet", f"{revision}^{{commit}}",
                      missing_status=1)
    if not commit:
        return None
    commit = commit.strip()
    label = label or revision

    def matching_plan(path):
        text = read_git(root, "show", f"{commit}:{path}")
        saved_task, sections = plan_document(text, lambda _: None)
        if saved_task == task:
            return f"{label}:{path}", sections
        return None

    if read_git(root, "ls-tree", "--name-only", commit, "--", PLAN).strip():
        active = matching_plan(PLAN)
        if active is not None:
            return active

    candidates = read_git(root, "grep", "-l", "-z", "-F", "-e", f"# {task} · ", commit,
                          "--", "work/PLAN-*.md", missing_status=1)
    matches = []
    for name in filter(None, (candidates or "").split("\0")):
        path = name.partition(":")[2]
        saved = matching_plan(path)
        if saved is not None:
            matches.append(saved)
    if len(matches) > 1:
        locations = ", ".join(path for path, _ in matches)
        raise ValueError(f"у задачи {task} несколько сохранённых планов: {locations}")
    return matches[0] if matches else None


def tree_entries(root, revision, directory):
    tree = read_git(root, "ls-tree", "-rtz", "--full-tree", revision, "--", directory)
    paths = {}
    for entry in filter(None, tree.split("\0")):
        metadata, path = entry.split("\t", 1)
        _, kind, object_id = metadata.split()
        paths[path] = kind, object_id
    return paths


def check_retained_named_plans(before, paths, old_index, index, errors):
    named_plans = {
        path for path, (kind, _) in before.items()
        if kind == "blob" and path != PLAN and is_plan_path(path)
    }
    for path in sorted(named_plans):
        if paths.get(path) != before[path]:
            errors.append(f"HEAD: сохраните отложенный план {path} из HEAD^ без изменений")
    missing_links = (named_plans & set(plan_links(old_index))) - set(plan_links(index))
    for path in sorted(missing_links):
        errors.append(f"HEAD:{INDEX}: сохраните ссылку на отложенный план {path} из HEAD^")


def backlog_value(text):
    value = text.strip()
    if len(value) >= 2 and value[0] == value[-1] and value[0] in "'\"":
        return value[1:-1]
    return value


def check_backlog_card(root, revision, label, task, status, errors):
    filename = re.compile(rf"{task}(?: - .+)?\.md", re.I)
    paths = [path for path, (kind, _) in tree_entries(root, revision, BACKLOG_TASKS.as_posix()).items()
             if kind == "blob" and PurePosixPath(path).parent == BACKLOG_TASKS
             and filename.fullmatch(PurePosixPath(path).name)]
    if len(paths) != 1:
        errors.append(f"{label}:{BACKLOG_TASKS}: нужна одна карточка {task}")
        return
    path = paths[0]
    source = f"{label}:{path}"
    lines = read_git(root, "show", f"{revision}:{path}").splitlines()
    if not lines or lines[0] != "---" or "---" not in lines[1:]:
        errors.append(f"{source}: нужна шапка карточки Backlog.md")
        return
    end = lines.index("---", 1)
    metadata = "\n".join(lines[1:end])
    for field, expected in (("id", task), ("status", status)):
        values = [backlog_value(value) for value in re.findall(rf"^{field}:([^\n]*)$", metadata, re.M)]
        if values != [expected]:
            errors.append(f"{source}: нужно {field}: {expected}")
    if status != "Done":
        return

    references = re.findall(r"^references:[ \t]*([^\n]*(?:\n[ \t]+[^\n]*)*)", metadata, re.M)
    urls = set()
    if len(references) == 1 and references[0].startswith("\n"):
        items = re.findall(r"^[ \t]+-[ \t]+([^\n]+)$", references[0], re.M)
        urls = {url for item in items if re.fullmatch(PULL_REQUEST, url := backlog_value(item))}
    if not urls:
        errors.append(f"{source}: в references нужна ссылка на PR репозитория Survival")

    body = list(markdown_lines("\n".join(lines[end + 1:]), keep_code=True))
    summaries = []
    for title, section in markdown_sections(body):
        if title in DONE_DETAIL_SECTIONS and any(line.strip() for line in section):
            errors.append(f"{source}: очистите «{title}» в карточке Done")
        if title == "Final Summary":
            summaries.append(section)
    if len(summaries) != 1:
        errors.append(f"{source}: нужен один раздел «## Final Summary»")
        return
    summary = "\n".join(line for line in summaries[0] if not line.startswith(("    ", "\t")))
    summary_urls = {match["link"] or match["bare"] for match in SUMMARY_PR.finditer(summary)}
    if not urls.intersection(summary_urls):
        errors.append(f"{source}: в Final Summary нужна та же ссылка на PR, что и в references")
    outcome = SUMMARY_PR_LABEL.sub("", SUMMARY_PR.sub("", summary))
    if not any(has_text(line.strip(" \t*_.:!?-")) for line in outcome.splitlines()):
        errors.append(f"{source}: в Final Summary нужен краткий итог работы")


def check_closed_plan(root, example, errors):
    if not (root / ".git").exists():
        errors.append("--closed-plan: в рабочей копии нет .git")
        return
    try:
        head = read_git(root, "rev-parse", "--verify", "HEAD^{commit}").strip()
        plan = read_git(root, "show", f"{head}^:{PLAN}")
        paths = tree_entries(root, head, "work")
        before = tree_entries(root, f"{head}^", "work")
        old_index = ""
        if INDEX in before and before[INDEX][0] == "blob":
            old_index = read_git(root, "show", f"{head}^:{INDEX}")
    except (ValueError, OSError) as exc:
        errors.append(f"--closed-plan: {exc}")
        return

    if PLAN in paths:
        errors.append(f"HEAD: после закрытия {PLAN} должен отсутствовать")
    if PLAN not in set(plan_links(old_index)):
        errors.append(f"HEAD^:{INDEX}: нужна ссылка на активный {PLAN}")

    def read(path):
        try:
            return read_git(root, "show", f"{head}:{path}")
        except (ValueError, OSError) as exc:
            errors.append(f"HEAD:{path}: {exc}")
            return ""

    index = read(INDEX)
    check_index(index, False, lambda path: path in paths and paths[path][0] == "blob",
                errors, closed=True)
    check_retained_named_plans(before, paths, old_index, index, errors)
    journals = {name: read(f"work/{name}") for name in JOURNALS}
    previous_plan = partial(read_saved_plan, root, f"{head}^^", label="HEAD^^")
    check_plan(plan, "HEAD^:" + PLAN, journals, errors, closing=True, example=example,
               previous_plan=previous_plan)
    task, _ = plan_document(plan, lambda _: None)
    if BACKLOG_ID.fullmatch(task):
        try:
            check_backlog_card(root, f"{head}^", "HEAD^", task, "Review", errors)
            check_backlog_card(root, head, "HEAD", task, "Done", errors)
        except (ValueError, OSError) as exc:
            errors.append(f"--closed-plan: {exc}")


def check_plan_files(root, mode, errors):
    try:
        work = project_path(root, "work")
        entries = sorted(work.glob("*"))
    except (OSError, ValueError) as exc:
        errors.append(f"work: {exc}")
        entries = []
    for path in entries:
        label = f"work/{path.name}"
        try:
            if project_path(root, label).is_dir():
                errors.append(f"Недопустимая папка {label}")
        except (OSError, ValueError) as exc:
            errors.append(f"{label}: {exc}")

    template = read_text(root, TEMPLATE, errors)
    example = None
    if template is not None:
        example = check_plan(template, TEMPLATE, {}, errors, template=True)

    if mode == "closed-plan":
        check_closed_plan(root, example, errors)
        return

    journals = {name: read_text(root, f"work/{name}", errors) or "" for name in JOURNALS}
    plan = read_text(root, PLAN, errors, optional=mode is None)
    index = read_text(root, INDEX, errors)
    if index is not None:
        def is_file(path):
            try:
                return project_path(root, path).is_file()
            except (OSError, ValueError) as exc:
                errors.append(f"{path}: {exc}")
                return False

        check_index(index, plan is not None, is_file, errors)
    if plan is not None:
        previous_plan = None
        if mode in ("require-plan", "close-plan"):
            previous_plan = partial(read_saved_plan, root, "HEAD")
        check_plan(plan, PLAN, journals, errors, closing=mode == "close-plan", example=example,
                   previous_plan=previous_plan)
