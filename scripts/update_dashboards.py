import json
import os
import re

def should_skip_target(expr):
    """Check if target should be skipped (already has pilot label or is infrastructure metric)."""
    return ('pilot=' in expr or
            'node_' in expr or
            'mysql_' in expr or
            'container_' in expr or
            expr.startswith('up{'))

def is_api_metric(expr):
    """Check if expression is an API metric that should be split by pilot."""
    api_metrics = [
        'vacation_api_up',
        'http_requests_total',
        'http_request_duration_seconds',
        'process_cpu_seconds_total',
        'process_resident_memory_bytes',
        'nodejs_gc_duration_seconds'
    ]
    return any(metric in expr for metric in api_metrics)

def add_pilot_label(expr, pilot_name):
    """Add pilot label to Prometheus expression."""
    if 'vacation_api_up' in expr:
        return expr.replace('vacation_api_up', f'vacation_api_up{{pilot="{pilot_name}"}}')
    elif '{' in expr:
        # Insert pilot label into existing label selector
        modified = re.sub(r'\{([^}]*)\}', rf'{{pilot="{pilot_name}",\1}}', expr, count=1)
        return modified.replace(f'{{pilot="{pilot_name}",}}', f'{{pilot="{pilot_name}"}}')
    else:
        # Add label selector
        pattern = r'(vacation_api_up|http_requests_total|http_request_duration_seconds\w*|process_cpu_seconds_total|process_resident_memory_bytes|nodejs_gc_duration_seconds\w*)'
        return re.sub(pattern, rf'\1{{pilot="{pilot_name}"}}', expr)

def update_job_name(expr, pilot_name):
    """Update job name in expression based on pilot."""
    if 'job="vacation-api"' in expr:
        return expr.replace('job="vacation-api"', f'job="{pilot_name}-api"')
    return expr

def update_legend(target, pilot_display_name):
    """Update legend format to include pilot name."""
    if 'legendFormat' in target:
        legend = target['legendFormat']
        if not legend.startswith(pilot_display_name):
            target['legendFormat'] = f"{pilot_display_name} - {legend}"

def create_pilot_target(target, expr, pilot_name, pilot_display_name, ref_id):
    """Create a new target for specific pilot."""
    new_target = target.copy()
    modified_expr = add_pilot_label(expr, pilot_name)
    modified_expr = update_job_name(modified_expr, pilot_name)
    new_target['expr'] = modified_expr
    new_target['refId'] = ref_id
    update_legend(new_target, pilot_display_name)
    return new_target

def add_color_overrides(panel):
    """Add color overrides for pilot distinction if not already present."""
    if 'fieldConfig' not in panel:
        panel['fieldConfig'] = {}
    if 'overrides' not in panel['fieldConfig']:
        panel['fieldConfig']['overrides'] = []

    # Check if overrides already exist
    has_nodejs_override = any(
        o.get('matcher', {}).get('options', '') in ['.*Node.js.*', '.*Node\\.js.*']
        for o in panel['fieldConfig']['overrides']
    )

    if not has_nodejs_override:
        panel['fieldConfig']['overrides'].extend([
            {
                "matcher": {"id": "byRegexp", "options": ".*Node.js.*"},
                "properties": [{"id": "color", "value": {"fixedColor": "green", "mode": "fixed"}}]
            },
            {
                "matcher": {"id": "byRegexp", "options": ".*\\.NET.*"},
                "properties": [{"id": "color", "value": {"fixedColor": "blue", "mode": "fixed"}}]
            }
        ])

def add_pilot_metrics(dashboard_path):
    """Update a dashboard to include both Node.js and .NET metrics."""

    with open(dashboard_path, 'r', encoding='utf-8') as f:
        dashboard = json.load(f)

    panels_updated = 0
    panels_skipped = []
    ref_ids = ['A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J', 'K', 'L', 'M', 'N', 'O', 'P']

    for panel in dashboard.get('panels', []):
        if 'targets' not in panel:
            continue

        original_targets = panel['targets'].copy()
        new_targets = []
        ref_id_counter = 0
        panel_updated = False

        for target in original_targets:
            if 'expr' not in target:
                new_targets.append(target)
                ref_id_counter += 1
                continue

            expr = target['expr']

            # Skip infrastructure metrics
            if should_skip_target(expr):
                new_targets.append(target)
                ref_id_counter += 1
                continue

            # Skip non-API metrics
            if not is_api_metric(expr):
                new_targets.append(target)
                ref_id_counter += 1
                continue

            panel_updated = True

            # Create Node.js target
            nodejs_target = create_pilot_target(target, expr, 'nodejs', 'Node.js', ref_ids[ref_id_counter])
            new_targets.append(nodejs_target)
            ref_id_counter += 1

            # Create .NET target (skip GC metrics which are Node.js specific)
            if 'nodejs_gc' not in expr:
                dotnet_target = create_pilot_target(target, expr, 'dotnet', '.NET', ref_ids[ref_id_counter])
                new_targets.append(dotnet_target)
                ref_id_counter += 1

        if panel_updated:
            panel['targets'] = new_targets
            panels_updated += 1
            add_color_overrides(panel)

    # Write back
    with open(dashboard_path, 'w', encoding='utf-8') as f:
        json.dump(dashboard, f, indent=2, ensure_ascii=False)

    return panels_updated, panels_skipped

# Process all dashboards (paths relative to script location)
script_dir = os.path.dirname(os.path.abspath(__file__))
project_root = os.path.dirname(script_dir)
dashboards_dir = os.path.join(project_root, "observability", "grafana", "dashboards")

dashboards = [
    os.path.join(dashboards_dir, "api-performance-dashboard.json"),
    os.path.join(dashboards_dir, "operational-health-dashboard.json"),
    os.path.join(dashboards_dir, "limits-scalability-dashboard.json"),
    os.path.join(dashboards_dir, "viability-dashboard.json"),
    os.path.join(dashboards_dir, "vacation-benchmark-dashboard.json")
]

print("Starting dashboard updates...")
print("=" * 80)

for dashboard_path in dashboards:
    dashboard_name = os.path.basename(dashboard_path)
    print(f"\nProcessing: {dashboard_name}")

    try:
        panels_updated, panels_skipped = add_pilot_metrics(dashboard_path)
        print(f"  [OK] Updated {panels_updated} panels")
        if panels_skipped:
            print(f"  - Skipped panels: {', '.join(panels_skipped)}")
    except Exception as e:
        print(f"  [ERROR] {str(e)}")
        import traceback
        traceback.print_exc()

print("\n" + "=" * 80)
print("Dashboard update complete!")