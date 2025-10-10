import json
import os
import re

def add_pilot_metrics(dashboard_path):
    """Update a dashboard to include both Node.js and .NET metrics."""

    with open(dashboard_path, 'r', encoding='utf-8') as f:
        dashboard = json.load(f)

    panels_updated = 0
    panels_skipped = []

    for panel in dashboard.get('panels', []):
        if 'targets' not in panel:
            continue

        original_targets = panel['targets'].copy()
        new_targets = []
        ref_id_counter = 0
        ref_ids = ['A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J', 'K', 'L', 'M', 'N', 'O', 'P']

        panel_updated = False

        for target in original_targets:
            if 'expr' not in target:
                new_targets.append(target)
                ref_id_counter += 1
                continue

            expr = target['expr']

            # Skip if already has pilot label or is a system/infrastructure metric
            if 'pilot=' in expr or \
               'node_' in expr or \
               'mysql_' in expr or \
               'container_' in expr or \
               expr.startswith('up{'):
                new_targets.append(target)
                ref_id_counter += 1
                continue

            # Check if this is an API metric that should be split by pilot
            is_api_metric = any(metric in expr for metric in [
                'vacation_api_up',
                'http_requests_total',
                'http_request_duration_seconds',
                'process_cpu_seconds_total',
                'process_resident_memory_bytes',
                'nodejs_gc_duration_seconds'
            ])

            if not is_api_metric:
                new_targets.append(target)
                ref_id_counter += 1
                continue

            panel_updated = True

            # Create Node.js version
            nodejs_target = target.copy()
            nodejs_expr = expr

            # Add pilot label for Node.js
            if 'vacation_api_up' in expr:
                nodejs_expr = expr.replace('vacation_api_up', 'vacation_api_up{pilot="nodejs"}')
            elif '{' in expr:
                # Insert pilot label into existing label selector
                nodejs_expr = re.sub(r'\{([^}]*)\}', r'{pilot="nodejs",\1}', expr, count=1)
                nodejs_expr = nodejs_expr.replace('{pilot="nodejs",}', '{pilot="nodejs"}')
            else:
                # Add label selector
                nodejs_expr = re.sub(r'(vacation_api_up|http_requests_total|http_request_duration_seconds\w*|process_cpu_seconds_total|process_resident_memory_bytes|nodejs_gc_duration_seconds\w*)',
                                    r'\1{pilot="nodejs"}', expr)

            # Update job name if present
            if 'job="vacation-api"' in nodejs_expr:
                nodejs_expr = nodejs_expr.replace('job="vacation-api"', 'job="nodejs-api"')

            nodejs_target['expr'] = nodejs_expr
            nodejs_target['refId'] = ref_ids[ref_id_counter]
            ref_id_counter += 1

            # Update legend format
            if 'legendFormat' in nodejs_target:
                legend = nodejs_target['legendFormat']
                if not legend.startswith('Node.js'):
                    nodejs_target['legendFormat'] = f"Node.js - {legend}"

            new_targets.append(nodejs_target)

            # Create .NET version
            dotnet_target = target.copy()
            dotnet_expr = expr

            # Skip GC metrics for .NET (Node.js specific)
            if 'nodejs_gc' in expr:
                continue

            # Add pilot label for .NET
            if 'vacation_api_up' in expr:
                dotnet_expr = expr.replace('vacation_api_up', 'vacation_api_up{pilot="dotnet"}')
            elif '{' in expr:
                # Insert pilot label into existing label selector
                dotnet_expr = re.sub(r'\{([^}]*)\}', r'{pilot="dotnet",\1}', expr, count=1)
                dotnet_expr = dotnet_expr.replace('{pilot="dotnet",}', '{pilot="dotnet"}')
            else:
                # Add label selector
                dotnet_expr = re.sub(r'(vacation_api_up|http_requests_total|http_request_duration_seconds\w*|process_cpu_seconds_total|process_resident_memory_bytes)',
                                    r'\1{pilot="dotnet"}', expr)

            # Update job name if present
            if 'job="vacation-api"' in dotnet_expr:
                dotnet_expr = dotnet_expr.replace('job="vacation-api"', 'job="dotnet-api"')

            dotnet_target['expr'] = dotnet_expr
            dotnet_target['refId'] = ref_ids[ref_id_counter]
            ref_id_counter += 1

            # Update legend format
            if 'legendFormat' in dotnet_target:
                legend = dotnet_target['legendFormat']
                if not legend.startswith('.NET'):
                    dotnet_target['legendFormat'] = f".NET - {legend}"

            new_targets.append(dotnet_target)

        if panel_updated:
            panel['targets'] = new_targets
            panels_updated += 1

            # Add color overrides for pilot distinction
            if 'fieldConfig' not in panel:
                panel['fieldConfig'] = {}
            if 'overrides' not in panel['fieldConfig']:
                panel['fieldConfig']['overrides'] = []

            # Check if overrides already exist
            has_nodejs_override = any(
                o.get('matcher', {}).get('options', '') == '.*Node.js.*' or
                o.get('matcher', {}).get('options', '') == '.*Node\\.js.*'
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

    # Write back
    with open(dashboard_path, 'w', encoding='utf-8') as f:
        json.dump(dashboard, f, indent=2, ensure_ascii=False)

    return panels_updated, panels_skipped

# Process all dashboards
dashboards = [
    "D:/Proyectos/Vacaciones/vacations-pilot/observability/grafana/dashboards/api-performance-dashboard.json",
    "D:/Proyectos/Vacaciones/vacations-pilot/observability/grafana/dashboards/operational-health-dashboard.json",
    "D:/Proyectos/Vacaciones/vacations-pilot/observability/grafana/dashboards/limits-scalability-dashboard.json",
    "D:/Proyectos/Vacaciones/vacations-pilot/observability/grafana/dashboards/viability-dashboard.json",
    "D:/Proyectos/Vacaciones/vacations-pilot/observability/grafana/dashboards/vacation-benchmark-dashboard.json"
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