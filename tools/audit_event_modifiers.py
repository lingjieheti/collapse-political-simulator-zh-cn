"""Build a read-only event index from an ILSpy export of the supported game build.

Developer-only dependencies: tree-sitter and tree-sitter-c-sharp. Supply a directory
containing the four event classes and the output path for EventModifierIndex.cs.
Game installation and play never require ILSpy or these packages.
"""
from pathlib import Path
import argparse
import operator
import re

from tree_sitter import Language, Parser
import tree_sitter_c_sharp

CLASSES = ('EventsScript', 'EventKosycinScript', 'EventLateStoriesScript', 'MysticalScript')
UNCHANGED = '-'
OPS = {'==': operator.eq, '!=': operator.ne, '<': operator.lt, '>': operator.gt,
       '<=': operator.le, '>=': operator.ge, '+': operator.add, '-': operator.sub}
WRITES = re.compile(r'\b(?:\w+\.)*modifies\[([0-9]+)\]\s*(\+\+|--|\+=|-=|=(?!=))\s*([^;]*)')


def walk(node):
    yield node
    for child in node.named_children:
        yield from walk(child)


def value(node, event, answer):
    if node is None:
        return None
    if node.type == 'parenthesized_expression':
        return value(node.named_children[0], event, answer)
    if node.type == 'binary_expression':
        left = value(node.child_by_field_name('left'), event, answer)
        right = value(node.child_by_field_name('right'), event, answer)
        op = node.child_by_field_name('operator').text.decode()
        if op == '&&':
            return False if left is False or right is False else (bool(left and right) if None not in (left, right) else None)
        if op == '||':
            return True if left is True or right is True else (bool(left or right) if None not in (left, right) else None)
        if op in OPS and None not in (left, right):
            return OPS[op](left, right)
        return None
    text = node.text
    if text == b'answer':
        return answer
    if text == b'event_number':
        return event
    if text.isdigit():
        return int(text)
    return None


def sections(node):
    pending = []
    for section in node.child_by_field_name('body').named_children:
        if section.type != 'switch_section':
            continue
        nodes = section.named_children
        if section.children[0].text == b'default':
            pending.append(None)
        else:
            key, *nodes = nodes
            raw = key.text.decode()
            pending.append(int(raw) if re.fullmatch(r'-?[0-9]+', raw) else raw)
        if nodes:
            yield tuple(pending), nodes
            pending = []


def merge(states):
    states = [s for s in states if s is not None]
    if not states:
        return None
    if len(states) == 1:
        return states[0]
    return {k: frozenset().union(*(s.get(k, (UNCHANGED,)) for s in states))
            for k in set().union(*(s.keys() for s in states))}


def join_paths(*paths):
    return {k: merge(p.get(k) for p in paths) for k in set().union(*(p.keys() for p in paths))}


def add(previous, delta):
    if previous == UNCHANGED:
        return '%+d' % delta
    if previous == '*':
        return '*'
    if previous.startswith('='):
        return '=' + str(int(previous[1:]) + delta)
    return '%+d' % (int(previous) + delta)


class Analyze:
    def __init__(self, event, answer, helpers):
        self.event = event
        self.answer = answer
        self.helpers = helpers
        self.visiting = set()

    def sequence(self, nodes, state):
        flow = {'next': state}
        for node in nodes:
            live = flow.pop('next', None)
            if live is None:
                break
            flow = join_paths(flow, self.statement(node, live))
        return flow

    def statement(self, node, state):
        kind = node.type
        if kind == 'block':
            return self.sequence(node.named_children, state)
        if kind == 'if_statement':
            test = value(node.child_by_field_name('condition'), self.event, self.answer)
            yes = node.child_by_field_name('consequence')
            no = node.child_by_field_name('alternative')
            return join_paths(self.statement(yes, state) if test is not False else {},
                              (self.statement(no, state) if no else {'next': state}) if test is not True else {})
        if kind == 'switch_statement':
            test = value(node.child_by_field_name('value'), self.event, self.answer)
            cases = list(sections(node))
            exact = [body for keys, body in cases if test is not None and test in keys]
            default = [body for keys, body in cases if None in keys]
            choices = [body for _, body in cases] if test is None else (exact or default)
            # A switch with no default may complete without executing any case.
            flows = [{'next': state}] if not choices or (test is None and not default) else []
            for body in choices:
                flow = self.sequence(body, state)
                if 'break' in flow:
                    flow['next'] = merge([flow.get('next'), flow.pop('break')])
                flows.append(flow)
            return join_paths(*flows)
        if kind in ('for_statement', 'foreach_statement', 'while_statement', 'do_statement'):
            # No iteration count is assumed. A write within a loop is conditional.
            flow = self.statement(node.child_by_field_name('body'), state)
            flow['next'] = merge([state, flow.get('next'), flow.pop('break', None), flow.pop('continue', None)])
            return flow
        if kind in ('break_statement', 'continue_statement'):
            return {kind.split('_')[0]: state}
        text = node.text.decode()
        result = state
        if 'modifies[' in text:
            for match in WRITES.finditer(text):
                key, op, rhs = match.groups()
                rhs = rhs.strip()
                index = int(key)
                previous = result.get(index, [UNCHANGED])
                arithmetic = re.fullmatch(r'answer\s*([+-])\s*(\d+)', rhs)
                number = int(rhs) if re.fullmatch(r'-?[0-9]+', rhs) else None
                if arithmetic:
                    number = OPS[arithmetic[1]](self.answer, int(arithmetic[2]))
                elif rhs == 'answer':
                    number = self.answer
                if op in ('++', '--'):
                    outcomes = [add(p, 1 if op == '++' else -1) for p in previous]
                elif number is not None and op in ('+=', '-='):
                    outcomes = [add(p, number if op == '+=' else -number) for p in previous]
                else:
                    outcomes = ['=' + str(number) if number is not None else '*']
                result = dict(result)
                result[index] = frozenset(outcomes)
        # Follow same-class helpers that write modifiers. A late-story election
        # override, for example, can live outside its main switch.
        for call in re.finditer(r'(?<![.\w])(\w+)\s*\(\s*a\b', text):
            name = call[1]
            if name in self.helpers and name not in self.visiting:
                self.visiting.add(name)
                helper = self.statement(self.helpers[name], result)
                self.visiting.remove(name)
                result = merge(helper.values())
        return {'return' if kind in ('return_statement', 'throw_statement') else 'next': result}


def collect(folder):
    parser = Parser(Language(tree_sitter_c_sharp.language()))
    events = {}
    for typ in CLASSES:
        root = parser.parse((folder / (typ + '.cs')).read_bytes()).root_node
        methods = {n.child_by_field_name('name').text.decode(): n.child_by_field_name('body')
                   for n in walk(root) if n.type == 'method_declaration'}
        helpers = {name: body for name, body in methods.items()
                   if not name.startswith('GetEventResult') and WRITES.search(body.text.decode())}
        for name, method in methods.items():
            if not name.startswith('GetEventResultAndProcessIt'):
                continue
            if any(n.type == 'goto_statement' for n in walk(method)):
                raise ValueError(f'New goto in {typ}.{name}: review control flow before regenerating')
            for switch in walk(method):
                if switch.type != 'switch_statement' or switch.child_by_field_name('value').text != b'event_number':
                    continue
                for keys, body in sections(switch):
                    for event in keys:
                        if not isinstance(event, int):
                            continue
                        # The patched dispatcher still contains the old body for
                        # event 2 inside its default. Its outer case wins.
                        events.setdefault(event, (body, helpers))
    return events


def encode(state):
    pieces = []
    for idx, outcomes in sorted(state.items()):
        if len(outcomes) == 1 and UNCHANGED not in outcomes:
            pieces.append(str(idx) + next(iter(outcomes)))
        elif outcomes != {UNCHANGED}:
            # Only enumerate alternatives when every active path resolves to
            # one of the given values. For eligibility checks keep the label
            # conditional even if there is only one possible active tier.
            tiers = [s[1:] for s in sorted(outcomes) if s.startswith('=') and int(s[1:]) > 0]
            finite = all(s == UNCHANGED or s.startswith('=') for s in outcomes)
            pieces.append(str(idx) + '?' + ('/'.join(tiers) if finite and idx in (4, 36) else ''))
    return ','.join(pieces)


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('sources', type=Path)
    ap.add_argument('output', type=Path)
    args = ap.parse_args()
    events = collect(args.sources)
    index = {}
    for event, (body, helpers) in sorted(events.items()):
        entries = []
        for answer in range(16):  # Largest stock selection page has 16 entries.
            flow = Analyze(event, answer, helpers).sequence(body, {})
            entries.append(encode(merge(flow.values()) or {}))
        if any(entries):
            while len(entries) > 1 and entries[-1] == entries[-2]:
                entries.pop()
            index[event] = ';'.join(entries)
    rows = ['// Generated by tools/audit_event_modifiers.py for Steam build 24949409.',
            'internal static partial class SaveNameLayout', '{',
            '    static string EventModifierRow(int eventNumber)', '    {', '        switch (eventNumber) {']
    for event, effects in index.items():
        rows.append(f'        case {event}: return "{effects}";')
    rows.extend(['        default: return null;', '        }', '    }', '}', ''])
    args.output.write_text('\n'.join(rows), encoding='utf-8')
    print(f'{len(events)} result cases, {len(index)} events with direct or same-class helper modifier effects')


if __name__ == '__main__':
    main()
