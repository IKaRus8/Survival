"""Из корня комплекта: python -B .codex/test_agent_system.py."""

import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest

from validate_agent_system import validate


MODEL_TABLE = """| Работа | `model` | `reasoning_effort` |
| --- | --- | --- |
| Главный чат | `gpt-6.3-astra` | `high` |
| Поиск по коду и документации, простая сверка или повтор известной проверки | `gpt-6.2-sol` | `medium` |
| Обычная разработка, диагностика, тесты, перенос утверждённого макета и штатное ревью | `gpt-6.2-sol` | `high` |
| Сложная реализация или диагностика, критическое независимое ревью | `gpt-6.2-sol` | `xhigh` |
| Субагент для конкретного открытого вопроса с существенным последствием ошибки | `gpt-6.3-astra` | `high` |
"""
WORKFLOW = f"""# Порядок работы

## Маршруты

| Работа | Кто выполняет |
| --- | --- |
| Продуктовые требования | `game_designer` |
| Макет | `ux_ui_designer` |
| Новый владелец состояния | `software_architect` до реализации |
| Правка кода | `unity_developer` → `code_reviewer` |
| Приёмка | `qa_engineer` после реализации и ревью |
| Документация систем | `technical_writer` |
| Техническое ревью | `code_reviewer` |

## Выбор модели

{MODEL_TABLE}
"""
ROUTE_PROFILES = (
    "game_designer", "ux_ui_designer", "software_architect", "unity_developer",
    "code_reviewer", "qa_engineer", "technical_writer",
)
ACTIVE_PLAN = """# sample · Проверка рабочего состояния

## Состояние
Статус: в работе
Сейчас: P2
Далее: подтвердить приёмку
Ревизия: a000000, до правок

## Задача
Проблема: при закрытии теряется источник
Цель: сохранить запись
Границы: план и журнал
Критерии: ссылка и источник читаются

## Preflight
Рабочая копия проверена

## Шаги
- [x] P1 | Оркестратор. Сверить базу | Ревизия известна | База сверена
- [ ] P2 | Исполнитель. Проверить передачу | Ссылка открывается | —

## Решения
- D1 | пользователь | Передать запись | Нужен ответ | сообщено

## Вопросы и находки

## Изменения плана

## Проверки

## Передача
"""
TEMPLATE = """# ID · Название

## Состояние
Статус: в работе
Сейчас: P1
Далее: следующий шаг задачи
Ревизия: начальная ревизия задачи

## Задача
Проблема: наблюдаемое отклонение
Цель: ожидаемый результат
Границы: разрешённая область работы
Критерии: проверяемый итог работы

## Preflight
Исходные факты и доступная среда выполнения

## Решение до кода
Вход, владелец, потребитель и проверка

## Шаги
- [ ] P1 | Автор. Выполнить поручение | Итог соответствует критерию | —

## Решения
## Вопросы и находки
## Изменения плана
## Проверки
Фактические результаты проверок

## Передача
Расположение результата и следующий ответственный
"""
READY_PLAN = (
    ACTIVE_PLAN.replace("Статус: в работе", "Статус: готово")
    .replace("Сейчас: P2", "Сейчас: —")
    .replace("- [ ] P2", "- [x] P2")
    .replace("Ссылка открывается | —", "Ссылка открывается | Запись найдена")
    .replace("## Проверки\n", "## Проверки\nСсылка прочитана в итоговом журнале\n")
    .replace("## Передача\n", "## Передача\nРезультат передан на итоговую проверку\n")
)
QUESTION = "- Q1 | передано | Вопрос по критерию | — | QUESTIONS.md#N-123"
QUESTION_ENTRY = "## N-123 — Приёмка\nИсточник: sample/Q1\nКак подтвердить результат?\n"
CARD_PATH = "backlog/tasks/surv-2 - Проверить-закрытие.md"
PR_URL = "https://github.com/IKaRus8/Survival/pull/27"
REVIEW_CARD = """---
id: SURV-2
title: Проверить закрытие
status: Review
labels: []
---
"""
DONE_CARD = REVIEW_CARD.replace("status: Review", f"""status: Done
references:
  - https://example.org/specification
  - {PR_URL}""") + f"""
## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Проверена передача записей. [PR #27]({PR_URL}).
<!-- SECTION:FINAL_SUMMARY:END -->
"""


class AgentSystemTests(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        self.write(".codex/agent-system/WORKFLOW.md", WORKFLOW)
        self.write(".codex/agent-system/templates/agent-task.md", "# Поручение\n")
        self.write(".codex/agent-system/templates/PROJECT.md", "# Правила проекта\n")
        self.write(".codex/agent-system/templates/PLAN.md", TEMPLATE)
        self.write(".agents/skills/task-flow/SKILL.md",
                   "---\nname: task-flow\ndescription: Правила передачи работы.\n---\n")
        for name in ROUTE_PROFILES:
            self.profile(name)
        for filename in ("README.md", "QUESTIONS.md", "TASK-CANDIDATES.md", "NOTES.md"):
            self.write(f"work/{filename}", "")

    def write(self, path, text):
        file = self.root / path
        file.parent.mkdir(parents=True, exist_ok=True)
        file.write_text(text, encoding="utf-8")
        return file

    def profile(self, name, link=".agents/skills/task-flow/SKILL.md"):
        return self.write(f".codex/agents/{name}.toml",
                          f'name = "{name}"\ndescription = "Проверяет задачи."\n'
                          f'developer_instructions = "Прочитай {link}."\n')

    def active(self, text=ACTIVE_PLAN, records=""):
        self.write("work/README.md", "[Активный план](PLAN.md)\n")
        return self.write("work/PLAN.md", text.replace(
            "## Вопросы и находки\n", f"## Вопросы и находки\n{records}\n"))

    def test_default_accepts_no_active_plan_and_additional_profile(self):
        self.profile("release_checker")
        self.assertEqual([], validate(self.root))
        self.assertIn("Нет файла work/PLAN.md", validate(self.root, plan_mode="require-plan"))

    def test_required_service_templates(self):
        self.write(".codex/agent-system/templates/PROJECT.md", " \n")
        (self.root / ".codex/agent-system/templates/agent-task.md").unlink()
        problems = "\n".join(validate(self.root))
        self.assertIn(".codex/agent-system/templates/PROJECT.md: шаблон пуст", problems)
        self.assertIn("Нет файла .codex/agent-system/templates/agent-task.md", problems)

    def test_routes_allow_details_after_task_marker(self):
        workflow = WORKFLOW.replace("Правка кода", "Правка кода, включая скрипты миграции")
        self.write(".codex/agent-system/WORKFLOW.md", workflow)
        self.assertEqual([], validate(self.root))

    def test_invalid_routes(self):
        cases = (
            ("`unity_developer` → `code_reviewer`", "`code_reviewer` → `unity_developer`",
             "нужен один маршрут «Правка кода» → `unity_developer` → `code_reviewer`"),
            ("`unity_developer` → `code_reviewer`", "`unity_developer` и `code_reviewer`",
             "нужен один маршрут «Правка кода» → `unity_developer` → `code_reviewer`"),
            ("`unity_developer`", "`developer_agent`", "нужен один маршрут «Правка кода»"),
            ("`game_designer`", "`product_designer`", "нужен один маршрут «Продуктовые требования»"),
            ("`qa_engineer`", "`unknown`", "нет профиля unknown"),
            ("`qa_engineer`", "`technical_writer`", "нужен один маршрут «Приёмка»"),
            ("| Приёмка | `qa_engineer` после реализации и ревью |\n", "", "таблица с заголовком и семью строками"),
            ("Приёмка |", "Приёмка | дополнительный |", "два столбца"),
            ("| Приёмка |", "| Макет |", "нужен один маршрут «Макет»"),
            ("до реализации", "после реализации", "нужен один маршрут «Новый владелец состояния»"),
            ("после реализации и ревью", "до ревью", "нужен один маршрут «Приёмка»"),
            ("\n|", "\n    |", "до трёх начальных пробелов"),
            ("\n|", "\n\t|", "без табуляции"),
            ("| Работа |", "|\tРабота |", "без табуляции"),
        )
        for before, after, expected in cases:
            with self.subTest(after=after):
                self.write(".codex/agent-system/WORKFLOW.md", WORKFLOW.replace(before, after))
                self.assertIn(expected, "\n".join(validate(self.root)))

    def test_swapped_roles_fail_for_both_tasks(self):
        workflow = (WORKFLOW.replace("`game_designer`", "`swap`")
                    .replace("`ux_ui_designer`", "`game_designer`")
                    .replace("`swap`", "`ux_ui_designer`"))
        self.write(".codex/agent-system/WORKFLOW.md", workflow)
        problems = "\n".join(validate(self.root))
        self.assertIn("нужен один маршрут «Продуктовые требования»", problems)
        self.assertIn("нужен один маршрут «Макет»", problems)

    def test_fake_routes_in_code_block_are_ignored(self):
        workflow = "## Маршруты\n\n```md\n" + WORKFLOW + "\n```\n"
        self.write(".codex/agent-system/WORKFLOW.md", workflow)
        self.assertIn("таблица с заголовком и семью строками", "\n".join(validate(self.root)))

    def test_model_choices_require_wordarena_pairs(self):
        cases = (
            ("`gpt-6.3-astra`", "`gpt-6.2-sol`", "нужна одна пара `gpt-6.3-astra` | `high`"),
            ("`medium`", "`high`", "нужна одна пара `gpt-6.2-sol` | `medium`"),
            ("`xhigh`", "по умолчанию", "нужна одна пара `gpt-6.2-sol` | `xhigh`"),
            ("`medium`", "medium", "нужна одна пара `gpt-6.2-sol` | `medium`"),
            ("`reasoning_effort`", "Усилие", "нужны столбцы"),
            ("## Выбор модели", "## Другой раздел", "нужен один раздел «## Выбор модели»"),
            (MODEL_TABLE, "```md\n" + MODEL_TABLE + "```\n", "таблица с заголовком и пятью строками"),
        )
        for before, after, expected in cases:
            with self.subTest(after=after):
                self.write(".codex/agent-system/WORKFLOW.md", WORKFLOW.replace(before, after, 1))
                self.assertIn(expected, "\n".join(validate(self.root)))

    def test_profile_checks_link_and_required_fields(self):
        for link, expected in (
            ("../.agents/skills/task-flow/SKILL.md", "укажите путь"),
            (".agents/skills/unavailable/SKILL.md", "нет доступного файла"),
        ):
            with self.subTest(link=link):
                self.profile("code_reviewer", link)
                self.assertIn(expected, "\n".join(validate(self.root)))
        self.write(".codex/agents/code_reviewer.toml", 'name = "other"\ndescription = ""\n')
        problems = "\n".join(validate(self.root))
        self.assertIn("Нет обязательного профиля code_reviewer", problems)
        self.assertIn("требуется текстовое поле description", problems)
        self.assertIn("требуется текстовое поле developer_instructions", problems)

    def test_skill_rejects_mismatched_name_and_multiline_description(self):
        self.write(".agents/skills/task-flow/SKILL.md",
                   "---\nname: other\ndescription: >\n  Правила передачи.\n---\n")
        problems = "\n".join(validate(self.root))
        self.assertIn("name должен совпадать", problems)
        self.assertIn("description должно занимать одну строку", problems)

    def test_skill_accepts_quoted_fields_with_comments(self):
        descriptions = (
            '"Передача: источник #1" # комментарий',
            "'Передача: ''источник #1''' # комментарий",
            "Передача записи # комментарий",
        )
        for description in descriptions:
            with self.subTest(description=description):
                self.write(".agents/skills/task-flow/SKILL.md",
                           f'---\nname: "task-flow" # навык\ndescription: {description}\n---\n')
                self.assertEqual([], validate(self.root))

    def test_skill_rejects_bare_non_text_values(self):
        for description in ("TRUE", "Null", "false # комментарий", "12", "1e3"):
            with self.subTest(description=description):
                self.write(".agents/skills/task-flow/SKILL.md",
                           f"---\nname: task-flow\ndescription: {description}\n---\n")
                self.assertIn("требуется однострочное текстовое поле description", "\n".join(validate(self.root)))

    def test_skill_requires_quotes_for_yaml_indicators(self):
        descriptions = (
            "- text", "-\ttext", "-", "? text", "?", ": text", ":",
            "@api", "%TAG", "`api", ", text", "]text", "}text",
            "text:", "text: detail", "text:\tdetail", "text: # detail",
        )
        for description in descriptions:
            with self.subTest(description=description):
                self.write(".agents/skills/task-flow/SKILL.md",
                           f"---\nname: task-flow\ndescription: {description}\n---\n")
                self.assertIn("требуется однострочное текстовое поле description", "\n".join(validate(self.root)))
                quoted = json.dumps(description)
                self.write(".agents/skills/task-flow/SKILL.md",
                           f"---\nname: task-flow\ndescription: {quoted}\n---\n")
                self.assertEqual([], validate(self.root))

    def test_skill_allows_plain_text_without_yaml_separators(self):
        for description in ("-text", "?tag", ":tag", "system:api"):
            with self.subTest(description=description):
                self.write(".agents/skills/task-flow/SKILL.md",
                           f"---\nname: task-flow\ndescription: {description}\n---\n")
                self.assertEqual([], validate(self.root))

    def test_invalid_step_decision_question_and_finding(self):
        cases = (
            (ACTIVE_PLAN.replace("| База сверена", "| —"), "", "P1: укажите фактический итог"),
            (ACTIVE_PLAN.replace("| пользователь |", "| исполнитель |"), "", "D1: допустимый автор"),
            (ACTIVE_PLAN, "- Q1 | открыто | Нужен ответ | P1 | —", "Q1: блокируемый шаг"),
            (ACTIVE_PLAN, "- F1 | передано | Найден пробел | — | NOTES.md#N-123",
             "F1: нет заголовка NOTES.md#N-123"),
        )
        for plan, records, expected in cases:
            with self.subTest(expected=expected):
                self.active(plan, records)
                self.assertIn(expected, "\n".join(validate(self.root, plan_mode="require-plan")))

    def test_close_plan_needs_evidence_and_reported_decisions(self):
        self.active(READY_PLAN.replace("| сообщено", "| ожидает"), QUESTION)
        problems = "\n".join(validate(self.root, plan_mode="close-plan"))
        self.assertIn("D1: до закрытия сообщите о решении", problems)
        self.assertIn("Q1: нет заголовка", problems)
        self.active(READY_PLAN, QUESTION)
        self.write("work/QUESTIONS.md", QUESTION_ENTRY)
        self.assertEqual([], validate(self.root, plan_mode="close-plan"))

    def test_surv_plan_id_must_be_canonical(self):
        for task in ("surv-2", "Surv-2", "surv-01", "SURV-02", "SURV-0", "SURV-demo", "SURV-"):
            self.active(READY_PLAN.replace("# sample ·", f"# {task} ·"))
            for mode in (None, "require-plan", "close-plan"):
                with self.subTest(task=task, mode=mode):
                    self.assertIn("нужен канонический ID карточки",
                                  "\n".join(validate(self.root, plan_mode=mode)))
        for task in ("SURV-2", "SURV-01", "DEMO-02"):
            self.active(READY_PLAN.replace("# sample ·", f"# {task} ·"))
            self.assertEqual([], validate(self.root, plan_mode="close-plan"))

    def test_closed_plan_requires_git(self):
        self.assertIn("--closed-plan: в рабочей копии нет .git",
                      validate(self.root, plan_mode="closed-plan"))

    def test_cli_modes_and_exit_codes(self):
        source = Path(__file__).resolve().parent
        for script in ("validate_agent_system.py", "validate_plan.py"):
            shutil.copyfile(source / script, self.root / ".codex" / script)

        def cli(*flags):
            return subprocess.run(
                [sys.executable, "-B", "-X", "utf8", str(self.root / ".codex/validate_agent_system.py"), *flags],
                cwd=self.root / "work", capture_output=True, encoding="utf-8", check=False,
            )

        self.assertEqual(0, cli().returncode)
        result = cli("--require-plan")
        self.assertEqual(1, result.returncode)
        self.assertIn("Нет файла work/PLAN.md", result.stderr)
        self.assertEqual(2, cli("--require-plan", "--close-plan").returncode)
        self.active(READY_PLAN)
        self.assertEqual(0, cli("--close-plan").returncode)

    def git(self, *args):
        subprocess.run(
            ["git", "-c", "user.name=Validator test", "-c", "user.email=test@example.invalid",
             "-c", "commit.gpgsign=false", "-c", f"core.hooksPath={self.root / 'no-hooks'}", *args],
            cwd=self.root, env={k: v for k, v in os.environ.items() if not k.upper().startswith("GIT_")},
            capture_output=True, check=True,
        )

    def commit(self, message):
        self.git("add", "--all")
        self.git("commit", "--quiet", "-m", message)

    @unittest.skipUnless(shutil.which("git"), "Для проверки истории требуется Git")
    def test_saved_plan_rejects_lost_records_and_unexplained_step(self):
        self.git("init", "--quiet")
        records = "- Q1 | открыто | Нужен ответ | — | —\n- F2 | открыто | Пробел проверяется | — | —"
        self.active(records=records)
        self.commit("Save current plan")
        updated = READY_PLAN.replace("- D1 |", "- D2 |").replace("- [x] P2", "- [x] P20")
        self.active(updated.replace("## Изменения плана\n", "## Изменения плана\nДобавлен P20.\n"))
        problems = "\n".join(validate(self.root, plan_mode="close-plan"))
        for record in ("D1", "Q1", "F2"):
            self.assertIn(f"{record}: восстановите ID записи из HEAD:work/PLAN.md", problems)
        self.assertIn("P2: укажите изменение шага из HEAD:work/PLAN.md", problems)

    @unittest.skipUnless(shutil.which("git"), "Для проверки закрывающего снимка требуется Git")
    def test_closed_plan_reads_snapshots_and_committed_handoff(self):
        self.git("init", "--quiet")
        active = self.active(READY_PLAN, QUESTION)
        self.write("work/QUESTIONS.md", QUESTION_ENTRY)
        self.assertEqual([], validate(self.root, plan_mode="close-plan"))
        self.commit("Save ready plan")
        active.unlink()
        self.write("work/README.md", "")
        self.write("work/QUESTIONS.md", QUESTION_ENTRY.replace("Источник: sample/Q1\n", ""))
        self.commit("Close plan without source")
        self.write("work/QUESTIONS.md", QUESTION_ENTRY)
        problems = "\n".join(validate(self.root, plan_mode="closed-plan"))
        self.assertIn("HEAD^:work/PLAN.md: Q1: в QUESTIONS.md#N-123 требуется строка", problems)
        self.git("add", "work/QUESTIONS.md")
        self.git("commit", "--quiet", "--amend", "--no-edit")
        self.active()
        self.assertEqual([], validate(self.root, plan_mode="closed-plan"))

    @unittest.skipUnless(shutil.which("git"), "Для проверки закрывающего снимка требуется Git")
    def test_closed_backlog_plan_reads_committed_card_and_same_pr(self):
        self.git("init", "--quiet")
        active = self.active(READY_PLAN.replace("# sample ·", "# SURV-2 ·"))
        card = self.write(CARD_PATH, REVIEW_CARD)
        self.commit("Save ready plan and Review card")
        active.unlink()
        self.write("work/README.md", "")
        self.write(CARD_PATH, DONE_CARD)
        self.commit("Close plan and record Done")
        self.assertEqual([], validate(self.root, plan_mode="closed-plan"))
        plain_summary = DONE_CARD.replace(f"[PR #27]({PR_URL})", f"PR: {PR_URL}")
        empty_sections = "## Description\n<!-- SECTION:DESCRIPTION:BEGIN -->\n\n<!-- SECTION:DESCRIPTION:END -->\n\n## Acceptance Criteria\n<!-- AC:BEGIN -->\n<!-- AC:END -->\n\n"
        self.write(CARD_PATH, plain_summary.replace("## Final Summary", empty_sections + "## Final Summary"))
        self.git("add", "--", CARD_PATH)
        self.git("commit", "--quiet", "--amend", "--no-edit")
        card.unlink()
        self.assertEqual([], validate(self.root, plan_mode="closed-plan"))

    @unittest.skipUnless(shutil.which("git"), "Для проверки закрывающего снимка требуется Git")
    def test_closed_backlog_plan_rejects_wrong_parent_status_and_lost_card(self):
        self.git("init", "--quiet")
        active = self.active(READY_PLAN.replace("# sample ·", "# SURV-2 ·"))
        card = self.write(CARD_PATH, REVIEW_CARD.replace("status: Review", "status: In Progress"))
        self.commit("Save ready plan without Review status")
        active.unlink()
        card.unlink()
        self.write("work/README.md", "")
        self.commit("Close plan and lose card")
        self.write(CARD_PATH, DONE_CARD)
        problems = "\n".join(validate(self.root, plan_mode="closed-plan"))
        self.assertIn(f"HEAD^:{CARD_PATH}: нужно status: Review", problems)
        self.assertIn("HEAD:backlog/tasks: нужна одна карточка SURV-2", problems)

    @unittest.skipUnless(shutil.which("git"), "Для проверки закрывающего снимка требуется Git")
    def test_closed_backlog_plan_rejects_invalid_done_card(self):
        self.git("init", "--quiet")
        active = self.active(READY_PLAN.replace("# sample ·", "# SURV-2 ·"))
        self.write(CARD_PATH, REVIEW_CARD)
        self.commit("Save ready plan and Review card")
        active.unlink()
        self.write("work/README.md", "")
        self.write(CARD_PATH, DONE_CARD)
        self.commit("Close plan and record Done")
        cases = (
            (DONE_CARD.replace("status: Done", "status: Review"), "нужно status: Done"),
            (DONE_CARD.replace("id: SURV-2", "id: SURV-20"), "нужно id: SURV-2"),
            (DONE_CARD.replace(PR_URL, "https://github.com/IKaRus8/WordArena/pull/27", 1),
             "в references нужна ссылка на PR репозитория Survival"),
            (DONE_CARD.replace(f"({PR_URL})", f"({PR_URL}0)"),
             "в Final Summary нужна та же ссылка на PR"),
            (DONE_CARD.replace("## Final Summary", "## Notes"), "нужен один раздел «## Final Summary»"),
            (DONE_CARD.replace("Проверена передача", "<!-- Проверена передача").replace(f"({PR_URL}).", f"({PR_URL}). -->"),
             "в Final Summary нужна та же ссылка на PR"),
            (DONE_CARD + "\n## Description\n<!-- SECTION:DESCRIPTION:BEGIN -->\nСценарий.\n"
             "<!-- SECTION:DESCRIPTION:END -->\n", "очистите «Description»"),
            (DONE_CARD + "\n## Acceptance Criteria\n<!-- AC:BEGIN -->\n- [x] #1 Сценарий пройден.\n"
             "<!-- AC:END -->\n", "очистите «Acceptance Criteria»"),
            (DONE_CARD + "\n## Implementation Plan\n1. Проверить переход.\n",
             "очистите «Implementation Plan»"),
            (DONE_CARD + "\n## Implementation Notes\nСохранён исходный URL.\n",
             "очистите «Implementation Notes»"),
            (DONE_CARD + "\n## Definition of Done\n- [x] Результат принят.\n",
             "очистите «Definition of Done»"),
            (DONE_CARD.replace("Проверена передача записей. ", ""), "в Final Summary нужен краткий итог работы"),
            (DONE_CARD.replace(f"Проверена передача записей. [PR #27]({PR_URL})", f"PR: {PR_URL}"),
             "в Final Summary нужен краткий итог работы"),
        )
        for card, expected in cases:
            with self.subTest(expected=expected):
                self.write(CARD_PATH, card)
                self.git("add", "--", CARD_PATH)
                self.git("commit", "--quiet", "--amend", "--no-edit")
                problems = "\n".join(validate(self.root, plan_mode="closed-plan"))
                self.assertIn(f"HEAD:{CARD_PATH}: {expected}", problems)

    @unittest.skipUnless(shutil.which("git"), "Для проверки закрывающего снимка требуется Git")
    def test_closed_plan_validates_parent_id_and_active_index_link(self):
        self.git("init", "--quiet")
        active = self.active(READY_PLAN.replace("# sample ·", "# surv-2 ·"))
        self.write("work/README.md", "")
        self.commit("Save plan with invalid ID and no index link")
        active.unlink()
        self.commit("Close invalid plan")
        problems = "\n".join(validate(self.root, plan_mode="closed-plan"))
        self.assertIn("HEAD^:work/PLAN.md: в заголовке нужен канонический ID карточки", problems)
        self.assertIn("HEAD^:work/README.md: нужна ссылка на активный work/PLAN.md", problems)

    @unittest.skipUnless(shutil.which("git"), "Для проверки закрывающего снимка требуется Git")
    def test_closed_plan_preserves_deferred_plan_content(self):
        self.git("init", "--quiet")
        active = self.active(READY_PLAN)
        deferred = self.write("work/PLAN-deferred.md", READY_PLAN.replace("# sample ·", "# other ·"))
        deferred_link = "[Отложенный план](PLAN-deferred.md)\n"
        self.write("work/README.md", "[Активный план](PLAN.md)\n" + deferred_link)
        self.commit("Save active and deferred plans")
        active.unlink()
        self.write("work/README.md", deferred_link)
        self.commit("Close only the active plan")
        self.assertEqual([], validate(self.root, plan_mode="closed-plan"))
        deferred.write_text("# Заменённый план\n", encoding="utf-8")
        self.git("add", "--", "work/PLAN-deferred.md")
        self.git("commit", "--quiet", "--amend", "--no-edit")
        self.assertIn("HEAD: сохраните отложенный план work/PLAN-deferred.md из HEAD^ без изменений",
                      validate(self.root, plan_mode="closed-plan"))

    @unittest.skipUnless(shutil.which("git"), "Для проверки закрывающего снимка требуется Git")
    def test_closed_legacy_plan_does_not_require_backlog_card(self):
        self.git("init", "--quiet")
        active = self.active(READY_PLAN.replace("# sample ·", "# SURV-01 ·"))
        self.commit("Save legacy plan")
        active.unlink()
        self.write("work/README.md", "")
        self.commit("Close legacy plan")
        self.assertEqual([], validate(self.root, plan_mode="closed-plan"))


if __name__ == "__main__":
    unittest.main()
