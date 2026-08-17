from __future__ import annotations

import argparse
import hashlib
import json
from dataclasses import asdict, dataclass
from pathlib import Path
from typing import Iterable


AUDIO_EXTENSIONS = frozenset({".mp3", ".ogg", ".wav", ".flac", ".m4a"})


@dataclass(frozen=True, slots=True)
class ChartAudit:
    path: str
    title: str
    artist: str
    creator: str
    difficulty: str
    mode: int | None
    keys: float | None
    audio_filename: str
    audio_exists: bool
    note_count: int
    hold_count: int
    duration_ms: int
    malformed_objects: int
    eligible_4k: bool
    issues: tuple[str, ...]
    chart_sha256: str
    audio_sha256: str | None


@dataclass(frozen=True, slots=True)
class DatasetAudit:
    root: str
    chart_count: int
    audio_file_count: int
    eligible_4k_count: int
    total_notes: int
    total_holds: int
    unique_titles: int
    unique_artists: int
    unique_creators: int
    duplicate_chart_groups: tuple[tuple[str, ...], ...]
    duplicate_audio_groups: tuple[tuple[str, ...], ...]
    warnings: tuple[str, ...]
    charts: tuple[ChartAudit, ...]


def _sections(text: str) -> dict[str, list[str]]:
    sections: dict[str, list[str]] = {}
    current = ""
    for raw_line in text.splitlines():
        line = raw_line.strip()
        if line.startswith("[") and line.endswith("]"):
            current = line[1:-1]
            sections.setdefault(current, [])
        elif current and line and not line.startswith("//"):
            sections[current].append(line)
    return sections


def _key_values(lines: Iterable[str]) -> dict[str, str]:
    values: dict[str, str] = {}
    for line in lines:
        key, separator, value = line.partition(":")
        if separator:
            values[key.strip()] = value.strip()
    return values


def _number(value: str | None) -> float | None:
    try:
        return float(value) if value is not None else None
    except ValueError:
        return None


def _sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as source:
        for chunk in iter(lambda: source.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def parse_chart(path: Path, root: Path) -> ChartAudit:
    text = path.read_text(encoding="utf-8-sig", errors="replace")
    sections = _sections(text)
    general = _key_values(sections.get("General", []))
    metadata = _key_values(sections.get("Metadata", []))
    difficulty = _key_values(sections.get("Difficulty", []))
    mode_number = _number(general.get("Mode"))
    keys = _number(difficulty.get("CircleSize"))
    mode = int(mode_number) if mode_number is not None else None
    audio_filename = general.get("AudioFilename", "")
    audio_path = path.parent / audio_filename
    audio_exists = bool(audio_filename) and audio_path.is_file()

    note_count = hold_count = malformed = 0
    first_time: int | None = None
    last_time: int | None = None
    for line in sections.get("HitObjects", []):
        fields = line.split(",")
        try:
            timestamp = int(fields[2])
            object_type = int(fields[3])
            end_time = timestamp
            if object_type & 128:
                hold_count += 1
                end_time = int(fields[5].split(":", 1)[0])
            note_count += 1
            first_time = timestamp if first_time is None else min(first_time, timestamp)
            last_time = end_time if last_time is None else max(last_time, end_time)
        except (IndexError, ValueError):
            malformed += 1

    issues: list[str] = []
    if mode != 3:
        issues.append("not_mania")
    if keys != 4:
        issues.append("not_4k")
    if not audio_exists:
        issues.append("missing_audio")
    if note_count == 0:
        issues.append("empty_chart")
    if malformed:
        issues.append("malformed_hit_objects")
    eligible = not issues
    return ChartAudit(
        path=path.relative_to(root).as_posix(),
        title=metadata.get("Title", ""),
        artist=metadata.get("Artist", ""),
        creator=metadata.get("Creator", ""),
        difficulty=metadata.get("Version", ""),
        mode=mode,
        keys=keys,
        audio_filename=audio_filename,
        audio_exists=audio_exists,
        note_count=note_count,
        hold_count=hold_count,
        duration_ms=0 if first_time is None or last_time is None else last_time - first_time,
        malformed_objects=malformed,
        eligible_4k=eligible,
        issues=tuple(issues),
        chart_sha256=_sha256(path),
        audio_sha256=_sha256(audio_path) if audio_exists else None,
    )


def _duplicate_groups(
    charts: Iterable[ChartAudit], attribute: str
) -> tuple[tuple[str, ...], ...]:
    groups: dict[str, list[str]] = {}
    for chart in charts:
        value = getattr(chart, attribute)
        if isinstance(value, str) and value:
            groups.setdefault(value, []).append(chart.path)
    return tuple(
        tuple(paths) for paths in groups.values() if len(paths) > 1
    )


def inspect_dataset(root: Path) -> DatasetAudit:
    resolved_root = root.resolve()
    if not resolved_root.is_dir():
        raise NotADirectoryError(f"Dataset directory not found: {resolved_root}")
    charts = tuple(
        parse_chart(path, resolved_root)
        for path in sorted(resolved_root.rglob("*.osu"))
    )
    audio_count = sum(
        1
        for path in resolved_root.rglob("*")
        if path.is_file() and path.suffix.lower() in AUDIO_EXTENSIONS
    )
    eligible_count = sum(chart.eligible_4k for chart in charts)
    warnings: list[str] = []
    if eligible_count < 300:
        warnings.append(
            f"Only {eligible_count} eligible 4K charts; hundreds to thousands are "
            "recommended before judging model generalization."
        )
    if any("not_4k" in chart.issues for chart in charts):
        warnings.append("Non-4K charts must be filtered or converted before training.")
    if any("missing_audio" in chart.issues for chart in charts):
        warnings.append("At least one chart references a missing audio file.")
    return DatasetAudit(
        root=str(resolved_root),
        chart_count=len(charts),
        audio_file_count=audio_count,
        eligible_4k_count=eligible_count,
        total_notes=sum(chart.note_count for chart in charts),
        total_holds=sum(chart.hold_count for chart in charts),
        unique_titles=len({chart.title for chart in charts if chart.title}),
        unique_artists=len({chart.artist for chart in charts if chart.artist}),
        unique_creators=len({chart.creator for chart in charts if chart.creator}),
        duplicate_chart_groups=_duplicate_groups(charts, "chart_sha256"),
        duplicate_audio_groups=_duplicate_groups(charts, "audio_sha256"),
        warnings=tuple(warnings),
        charts=charts,
    )


def render_markdown(report: DatasetAudit) -> str:
    hold_ratio = report.total_holds / report.total_notes if report.total_notes else 0
    lines = [
        "# osu! 데이터셋 검사 보고서",
        "",
        "## 요약",
        "",
        f"- 전체 채보: **{report.chart_count}개**",
        f"- 4K Mania 학습 적합: **{report.eligible_4k_count}개**",
        f"- 오디오 파일: **{report.audio_file_count}개**",
        f"- 노트: **{report.total_notes:,}개** (롱노트 {report.total_holds:,}개, {hold_ratio:.1%})",
        f"- 고유 곡/아티스트/매퍼: **{report.unique_titles}/{report.unique_artists}/{report.unique_creators}**",
        f"- 동일 채보/오디오 그룹: **{len(report.duplicate_chart_groups)}/{len(report.duplicate_audio_groups)}**",
        "",
        "## 판정",
        "",
    ]
    lines.extend(f"- ⚠️ {warning}" for warning in report.warnings)
    lines.extend(["", "## 채보별 결과", "", "| 파일 | Mode | 키 | 노트 | LN | 오디오 | 판정 |", "|---|---:|---:|---:|---:|---|---|"])
    for chart in report.charts:
        verdict = "적합" if chart.eligible_4k else ", ".join(chart.issues)
        lines.append(
            f"| {chart.path.replace('|', '&#124;')} | {chart.mode} | {chart.keys:g} | "
            f"{chart.note_count} | {chart.hold_count} | "
            f"{'OK' if chart.audio_exists else '누락'} | {verdict} |"
        )
    lines.extend([
        "",
        "## 권장 조치",
        "",
        "1. `eligible_4k=true`인 채보만 현재 4레인 모델 학습에 사용합니다.",
        "2. 곡 단위로 train/validation/test를 분리해 같은 곡이 여러 분할에 들어가지 않게 합니다.",
        "3. 최소 수백 곡, 가능하면 수천 채보까지 확장한 뒤 난이도·BPM·장르 분포를 다시 검사합니다.",
        "4. 생성 결과는 노트 밀도, 동시치기, 롱노트 비율과 실제 플레이 테스트로 평가합니다.",
        "",
    ])
    return "\n".join(lines)


def main() -> None:
    parser = argparse.ArgumentParser(description="Inspect an osu! dataset for 4K Mania training.")
    parser.add_argument("dataset", type=Path)
    parser.add_argument("--markdown", type=Path, default=Path("dataset_report.md"))
    parser.add_argument("--json", type=Path, default=Path("dataset_report.json"))
    arguments = parser.parse_args()
    report = inspect_dataset(arguments.dataset)
    arguments.markdown.write_text(render_markdown(report), encoding="utf-8")
    arguments.json.write_text(
        json.dumps(asdict(report), ensure_ascii=False, indent=2), encoding="utf-8"
    )
    print(f"Inspected {report.chart_count} charts; {report.eligible_4k_count} eligible.")


if __name__ == "__main__":
    main()
