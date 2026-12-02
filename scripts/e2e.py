#!/usr/bin/env python3
"""End-to-end checks against a running API (stdlib only, Python 3.8+).

Covers every endpoint plus large bulk loads sent from JSON files:

    python3 scripts/e2e.py                                  # http://localhost:5000
    python3 scripts/e2e.py --base-url http://localhost:8080 --api-key <key>
    python3 scripts/e2e.py --batches 20                     # 20 000 users in bulk
    python3 scripts/e2e.py --keep-files --files-dir ./big   # keep the generated JSON files

Every run uses a unique id in the emails and currency codes, so it can be
repeated on the same database. Users it creates are deleted at the end
(`--keep-data` skips that). Currencies have no DELETE endpoint and stay.
Exit code 0 if every check passed, 1 otherwise.
"""
import argparse
import http.client
import json
import os
import sys
import tempfile
import threading
import time
import uuid
from concurrent.futures import ThreadPoolExecutor
from urllib.parse import urlparse

GREEN, RED, DIM, RESET = "\033[32m", "\033[31m", "\033[2m", "\033[0m"
if not sys.stdout.isatty():
    GREEN = RED = DIM = RESET = ""

results = {"ok": 0, "fail": 0}
failures = []


def check(name, condition, detail=""):
    if condition:
        results["ok"] += 1
        print(f"  {GREEN}ok{RESET}   {name}")
    else:
        results["fail"] += 1
        failures.append(name)
        print(f"  {RED}FAIL{RESET} {name} {DIM}{detail}{RESET}")
    return condition


warnings = []


def warn_if(condition, message):
    if condition:
        warnings.append(message)
        print(f"  {RED}WARN{RESET} {message}")


def section(title):
    print(f"\n== {title}")


class Api:
    def __init__(self, base_url, api_key):
        u = urlparse(base_url)
        self.host, self.port = u.hostname, u.port or (443 if u.scheme == "https" else 80)
        self.https = u.scheme == "https"
        self.api_key = api_key

    def request(self, method, path, body=None, raw=None, key="default", timeout=300, early_response=False):
        """Return (status, parsed_json_or_None, headers, seconds). raw = bytes body."""
        conn_cls = http.client.HTTPSConnection if self.https else http.client.HTTPConnection
        conn = conn_cls(self.host, self.port, timeout=timeout)
        headers = {}
        k = self.api_key if key == "default" else key
        if k is not None:
            headers["X-API-KEY"] = k
        data = raw
        if body is not None:
            data = json.dumps(body).encode()
        if data is not None:
            headers["Content-Type"] = "application/json"
        start = time.perf_counter()
        try:
            if early_response and data is not None:
                # Send only the headers, then read the answer: Kestrel rejects an
                # oversized body from Content-Length and closes the socket.
                conn.putrequest(method, path)
                for hk, hv in {**headers, "Content-Length": str(len(data))}.items():
                    conn.putheader(hk, hv)
                conn.endheaders()
            else:
                conn.request(method, path, body=data, headers=headers)
            resp = conn.getresponse()
            payload = resp.read()
            elapsed = time.perf_counter() - start
            try:
                parsed = json.loads(payload) if payload else None
            except ValueError:
                parsed = None
            return resp.status, parsed, dict(resp.getheaders()), elapsed
        except (ConnectionError, http.client.HTTPException, OSError) as exc:
            # Kestrel may close the socket while we are still sending an oversized body.
            return -1, {"transport_error": repr(exc)}, {}, time.perf_counter() - start
        finally:
            conn.close()


def fetch_all_users(api, **q):
    qs = "&".join(f"{k}={v}" for k, v in q.items())
    status, body, _, secs = api.request("GET", "/users" + ("?" + qs if qs else ""))
    return status, body, secs


# --------------------------------------------------------------------------- #
def test_health_and_auth(api):
    section("Health and API key")
    s, _, _, _ = api.request("GET", "/health", key=None)
    check("GET /health without key -> 200", s == 200, s)
    s, _, _, _ = api.request("GET", "/users", key=None)
    check("GET /users without key -> 401", s == 401, s)
    s, _, _, _ = api.request("GET", "/users", key="wrong-key")
    check("GET /users with wrong key -> 401", s == 401, s)
    s, _, _, _ = api.request("GET", "/currencies", key="")
    check("empty key -> 401", s == 401, s)


def test_users(api, run, created_users):
    section("Users (U1-U5)")
    email = f"e2e-{run}-crud@test.com"
    s, body, h, _ = api.request("POST", "/users", {"name": "E2E User", "email": email, "password": "Password123!"})
    ok = check("POST /users -> 201", s == 201, f"{s} {body}")
    if not ok:
        return None
    uid = body["id"]
    created_users.append(uid)
    check("201 carries Location", h.get("Location", "").endswith(f"/users/{uid}"), h)
    check("response has no password/hash", "password" not in json.dumps(body).lower(), body)
    check("new user is active", body.get("isActive") is True, body)

    s, body, _, _ = api.request("GET", f"/users/{uid}")
    check("GET /users/{id} -> 200", s == 200 and body["email"] == email, f"{s} {body}")

    s, body, _, _ = api.request("POST", "/users", {"name": "Dup", "email": email.upper(), "password": "Password123!"})
    check("duplicate email (case-insensitive) -> 409", s == 409, f"{s} {body}")

    for label, payload in [
        ("empty name", {"name": "", "email": "a@b.com"}),
        ("bad email", {"name": "X", "email": "not-an-email"}),
        ("name > 100 chars", {"name": "x" * 101, "email": f"long-{run}@t.com"}),
        ("short password", {"name": "X", "email": f"sp-{run}@t.com", "password": "short"}),
    ]:
        s, body, _, _ = api.request("POST", "/users", payload)
        check(f"POST /users {label} -> 400", s == 400, f"{s} {body}")

    s, body, _, _ = api.request("PUT", f"/users/{uid}", {"name": "Renamed", "email": email, "isActive": False})
    check("PUT /users/{id} -> 200", s == 200 and body["name"] == "Renamed" and body["isActive"] is False, f"{s} {body}")

    s, body, _, _ = api.request("GET", "/users?isActive=false")
    check("GET /users?isActive=false includes it", s == 200 and any(u["id"] == uid for u in body), s)
    s, body, _, _ = api.request("GET", "/users?isActive=true")
    check("GET /users?isActive=true excludes it", s == 200 and all(u["id"] != uid for u in body), s)

    s, _, _, _ = api.request("GET", "/users/999999999")
    check("GET unknown user -> 404", s == 404, s)
    s, _, _, _ = api.request("PUT", "/users/999999999", {"name": "N", "email": "n@t.com", "isActive": True})
    check("PUT unknown user -> 404", s == 404, s)
    s, _, _, _ = api.request("DELETE", "/users/999999999")
    check("DELETE unknown user -> 404", s == 404, s)
    return uid


def test_addresses_and_cascade(api, run, created_users):
    section("Addresses (D1-D4) and cascade delete")
    s, body, _, _ = api.request("POST", "/users", {"name": "Owner", "email": f"e2e-{run}-owner@test.com"})
    if not check("create owner -> 201", s == 201, f"{s} {body}"):
        return
    uid = body["id"]
    created_users.append(uid)

    ids = []
    for i in range(3):
        s, body, h, _ = api.request("POST", f"/users/{uid}/addresses",
                                    {"street": f"Calle {i}", "city": "Asunción", "country": "PY", "zipCode": "1234"})
        check(f"POST address #{i} -> 201", s == 201 and h.get("Location"), f"{s} {body}")
        if s == 201:
            ids.append(body["id"])

    s, body, _, _ = api.request("GET", f"/users/{uid}/addresses")
    check("GET addresses lists 3", s == 200 and len(body) == 3, f"{s} {body}")

    s, body, _, _ = api.request("PUT", f"/addresses/{ids[0]}",
                                {"street": "Nueva 99", "city": "Luque", "country": "PY", "zipCode": "5678"})
    check("PUT address -> 200", s == 200 and body["street"] == "Nueva 99", f"{s} {body}")

    s, _, _, _ = api.request("POST", "/users/999999999/addresses", {"street": "S", "city": "C", "country": "PY"})
    check("POST address for unknown user -> 404", s == 404, s)
    s, _, _, _ = api.request("POST", f"/users/{uid}/addresses", {"street": "", "city": "C", "country": "PY"})
    check("POST address empty street -> 400", s == 400, s)
    s, _, _, _ = api.request("POST", f"/users/{uid}/addresses",
                             {"street": "S", "city": "C", "country": "PY", "zipCode": "z" * 21})
    check("POST address zipCode > 20 -> 400", s == 400, s)

    s, _, _, _ = api.request("DELETE", f"/addresses/{ids[2]}")
    check("DELETE address -> 204", s == 204, s)
    s, _, _, _ = api.request("DELETE", f"/addresses/{ids[2]}")
    check("DELETE same address again -> 404", s == 404, s)

    s, _, _, _ = api.request("DELETE", f"/users/{uid}")
    check("DELETE user -> 204", s == 204, s)
    created_users.remove(uid)
    s, body, _, _ = api.request("GET", f"/users/{uid}/addresses")
    check("addresses gone after deleting the user (cascade)", s == 404 or (s == 200 and body == []), f"{s} {body}")
    s, _, _, _ = api.request("PUT", f"/addresses/{ids[0]}", {"street": "x", "city": "c", "country": "PY"})
    check("PUT on cascaded address -> 404", s == 404, s)


def test_currencies(api, run):
    section("Currencies (C1-C3)")
    s, body, _, _ = api.request("GET", "/currencies")
    codes = {c["code"] for c in body} if s == 200 else set()
    check("GET /currencies has seeded PYG and USD", {"PYG", "USD"} <= codes, f"{s} {codes}")

    s, body, _, _ = api.request("POST", "/currency/convert",
                                {"fromCurrencyCode": "USD", "toCurrencyCode": "PYG", "amount": 100})
    check("convert 100 USD -> 730000 PYG", s == 200 and float(body["convertedAmount"]) == 730000, f"{s} {body}")
    s, body, _, _ = api.request("POST", "/currency/convert",
                                {"fromCurrencyCode": "USD", "toCurrencyCode": "USD", "amount": 55.5})
    check("convert same currency is identity", s == 200 and float(body["convertedAmount"]) == 55.5, f"{s} {body}")

    code = "E" + run[:8].upper()
    s, body, h, _ = api.request("POST", "/currencies", {"code": code, "name": "E2E coin", "rateToBase": 8000})
    check("POST /currencies -> 201", s == 201 and h.get("Location"), f"{s} {body}")
    s, _, _, _ = api.request("POST", "/currencies", {"code": code, "name": "Again", "rateToBase": 1})
    check("duplicate currency code -> 409", s == 409, s)
    s, _, _, _ = api.request("POST", "/currencies", {"code": "", "name": "x", "rateToBase": 1})
    check("empty code -> 400", s == 400, s)
    s, _, _, _ = api.request("POST", "/currencies", {"code": code + "Z", "name": "x", "rateToBase": 0})
    check("rateToBase 0 -> 400", s == 400, s)
    s, _, _, _ = api.request("POST", "/currencies", {"code": "L" * 11, "name": "x", "rateToBase": 1})
    check("code > 10 chars -> 400", s == 400, s)

    s, body, _, _ = api.request("POST", "/currency/convert",
                                {"fromCurrencyCode": code, "toCurrencyCode": "USD", "amount": 10})
    expected = round(10 * 8000 / 7300, 2)
    check(f"convert 10 {code} -> USD ≈ {expected}", s == 200 and abs(float(body["convertedAmount"]) - expected) <= 0.01,
          f"{s} {body}")
    s, _, _, _ = api.request("POST", "/currency/convert",
                             {"fromCurrencyCode": "NOPE", "toCurrencyCode": "USD", "amount": 1})
    check("convert unknown currency -> 404", s == 404, s)
    s, _, _, _ = api.request("POST", "/currency/convert",
                             {"fromCurrencyCode": "USD", "toCurrencyCode": "PYG", "amount": -5})
    check("convert negative amount -> 400", s == 400, s)
    s, _, _, _ = api.request("POST", "/currency/convert",
                             {"fromCurrencyCode": "USD", "toCurrencyCode": "PYG", "amount": 0})
    check("convert amount 0 -> 400", s == 400, s)

    # many conversions in parallel (the handler reads both rates with Task.WhenAll)
    def one(i):
        s, b, _, _ = api.request("POST", "/currency/convert",
                                 {"fromCurrencyCode": "USD", "toCurrencyCode": "PYG", "amount": i + 1})
        return s == 200 and float(b["convertedAmount"]) == (i + 1) * 7300
    with ThreadPoolExecutor(16) as ex:
        res = list(ex.map(one, range(300)))
    check("300 parallel conversions all correct", all(res), f"{res.count(False)} wrong")


# --------------------------------------------------------------------------- #
def make_bulk_file(path, run, batch, n, bad_every=0, with_password=True, dup_in_batch=0):
    """Write a bulk JSON file with n users. Returns expected (valid, invalid, dup_in_batch)."""
    users, invalid = [], 0
    for i in range(n):
        email = f"e2e-{run}-b{batch}-{i}@test.com"
        item = {"name": f"Bulk User {batch}-{i}", "email": email}
        if with_password:
            item["password"] = "Password123!"
        if bad_every and i % bad_every == bad_every - 1:
            item["email"] = f"broken-email-{i}"  # invalid format
            invalid += 1
        users.append(item)
    dups = 0
    for d in range(min(dup_in_batch, n)):
        replaced = users[n - 1 - d]
        if "broken" in replaced["email"]:
            invalid -= 1  # the overwritten item was invalid; it now fails as a repeat instead
        users[n - 1 - d] = dict(users[d])  # same email as an earlier item
        dups += 1
    with open(path, "w", encoding="utf-8") as fh:
        json.dump({"users": users}, fh, ensure_ascii=False)
    return invalid, dups


def post_file(api, path, timeout=600):
    with open(path, "rb") as fh:
        raw = fh.read()
    return api.request("POST", "/users/bulk", raw=raw, timeout=timeout), len(raw)


def cleanup_by_prefix(api, run):
    s, body, _ = fetch_all_users(api)
    if s != 200:
        return 0
    ids = [u["id"] for u in body if f"e2e-{run}-" in u["email"]]
    with ThreadPoolExecutor(8) as ex:
        list(ex.map(lambda i: api.request("DELETE", f"/users/{i}"), ids))
    return len(ids)


def test_bulk_small(api, run, files_dir):
    section("Bulk: the exact payload from the statement (sample-data)")
    sample = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "sample-data", "bulk_users_test.json")
    if not os.path.exists(sample):
        print("  (sample-data/bulk_users_test.json not found, skipped)")
        return
    # Rewrite emails with the run id so the test is repeatable.
    with open(sample, encoding="utf-8") as fh:
        data = json.load(fh)
    for u in data["users"]:
        u["email"] = u["email"].replace("@", f"+{run}@")
    path = os.path.join(files_dir, "sample-bulk.json")
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(data, fh)
    (s, body, _, secs), _ = post_file(api, path)
    check("bulk of 4 -> 200 created=4 failed=0",
          s == 200 and body["total"] == 4 and body["created"] == 4 and body["failed"] == 0, f"{s} {body}")
    (s, body, _, _), _ = post_file(api, path)
    check("same file again -> every item fails (already exist)",
          s == 200 and body["created"] == 0 and body["failed"] == 4 and len(body["errors"]) == 4, f"{s} {body}")
    s, body, _, _ = api.request("POST", "/users/bulk", {"users": [{"name": "OK", "email": f"mix-{run}@t.com"},
                                                                  {"name": "Bad", "email": "nope"}]})
    check("mixed batch: created=1 failed=1, error index base 0",
          s == 200 and body["created"] == 1 and body["failed"] == 1 and body["errors"][0]["index"] == 1, f"{s} {body}")


def test_bulk_big(api, run, files_dir, batches, size, created_counter):
    section(f"Bulk: {batches} files x {size} users (valid, invalid and repeated mixed in)")
    s, before, _ = fetch_all_users(api)
    count_before = len(before) if s == 200 else -1
    total_created = total_users = 0
    t_all = time.perf_counter()
    for b in range(batches):
        path = os.path.join(files_dir, f"bulk-{b:03d}.json")
        # every 50th item has a malformed email, the last 10 repeat earlier emails of the same file
        bad, dups = make_bulk_file(path, run, b, size, bad_every=50, dup_in_batch=10)
        (s, body, _, secs), nbytes = post_file(api, path)
        if not check(f"file {b + 1}/{batches} ({nbytes / 1024:.0f} KB, {size} users) -> 200 in {secs:.1f}s", s == 200,
                     f"{s} {body}"):
            continue
        expected_failed = bad + dups
        check(f"  total={size}", body["total"] == size, body.get("total"))
        check(f"  created + failed == total", body["created"] + body["failed"] == body["total"], body)
        check(f"  failed == len(errors)", body["failed"] == len(body["errors"]), body)
        check(f"  failed == expected ({expected_failed}: {bad} invalid + {dups} repeated)",
              body["failed"] == expected_failed, f"failed={body['failed']} expected={expected_failed}")
        idx = [e["index"] for e in body["errors"]]
        check("  errors sorted by index, base 0, within range", idx == sorted(idx) and all(0 <= i < size for i in idx),
              idx[:5])
        if b == 0:
            reasons = {e["reason"] for e in body["errors"]}
            check("  error reasons are informative", all(len(r) > 5 for r in reasons), reasons)
        total_created += body["created"]
        total_users += size
    wall = time.perf_counter() - t_all
    rate = total_users / wall if wall else 0
    print(f"  {DIM}{total_users} users sent, {total_created} created in {wall:.1f}s ({rate:.0f} users/s){RESET}")

    s, after, secs = fetch_all_users(api)
    check(f"GET /users returns {total_created} more than before (read side sees every write)",
          s == 200 and len(after) - count_before == total_created,
          f"before={count_before} after={len(after) if s == 200 else s} created={total_created}")
    print(f"  {DIM}GET /users with {len(after) if s == 200 else '?'} rows took {secs:.2f}s{RESET}")
    s, act, _ = fetch_all_users(api, isActive="true")
    check("filter isActive=true still works at scale", s == 200 and len(act) >= total_created, s)

    # Spot-check a few of the created rows individually.
    if s == 200:
        mine = [u for u in after if f"e2e-{run}-b0-" in u["email"]]
        check("bulk users are stored lower-cased and active",
              mine and all(u["email"] == u["email"].lower() and u["isActive"] for u in mine), mine[:1])
    created_counter.append(total_created)
    return total_created


def test_bulk_no_password(api, run, files_dir):
    section("Bulk: users without password (optional field)")
    path = os.path.join(files_dir, "bulk-nopass.json")
    make_bulk_file(path, run, 900, 500, with_password=False)
    (s, body, _, secs), _ = post_file(api, path)
    check(f"500 users without password -> created=500 in {secs:.1f}s", s == 200 and body["created"] == 500, f"{s} {body}")


def test_bulk_limits(api, run, files_dir):
    section("Bulk: limits (statement-independent caps from appsettings Bulk)")
    s, body, _, _ = api.request("POST", "/users/bulk", {"users": []})
    check("empty list -> 400", s == 400, f"{s} {body}")
    s, body, _, _ = api.request("POST", "/users/bulk", {})
    check("missing users -> 400", s == 400, f"{s} {body}")
    s, _, _, _ = api.request("POST", "/users/bulk", raw=b"{not json")
    check("malformed JSON -> 400", s == 400, s)

    over = [{"name": "N", "email": f"over-{run}-{i}@t.com"} for i in range(1001)]
    s, body, _, _ = api.request("POST", "/users/bulk", {"users": over})
    check("1001 items -> 400", s == 400, f"{s} {str(body)[:200]}")

    huge = json.dumps({"users": [{"name": "N", "email": f"h-{run}@t.com"}], "pad": "x" * (6 * 1024 * 1024)}).encode()
    path = os.path.join(files_dir, "oversize-6MB.json")
    with open(path, "wb") as fh:
        fh.write(huge)
    s, body, _, _ = api.request("POST", "/users/bulk", raw=huge, early_response=True)
    check("body of 6 MB -> 413", s == 413, f"{s} {str(body)[:200]}")
    s, _, _, _ = api.request("GET", "/health", key=None)
    check("API still healthy after the oversized body", s == 200, s)


def test_bulk_concurrency(api, run, files_dir, size):
    section("Bulk: two simultaneous loads (one at a time) and reads during a load")
    pa, pb = (os.path.join(files_dir, f"conc-{n}.json") for n in "ab")
    make_bulk_file(pa, run, 801, size)
    make_bulk_file(pb, run, 802, size)

    outcomes = {}
    read_codes, read_secs = [], []
    stop = threading.Event()

    def load(name, path, delay):
        time.sleep(delay)
        (s, body, _, secs), _ = post_file(api, path)
        outcomes[name] = (s, body, secs)

    def reader():
        while not stop.is_set():
            s, _, _, secs = api.request("GET", "/currencies")
            read_codes.append(s)
            read_secs.append(secs)
            s, _, _, secs = api.request("GET", "/health", key=None)
            read_codes.append(s)
            read_secs.append(secs)
            time.sleep(0.05)

    rt = threading.Thread(target=reader)
    rt.start()
    with ThreadPoolExecutor(2) as ex:
        fa = ex.submit(load, "A", pa, 0)
        fb = ex.submit(load, "B", pb, 0.3)
        fa.result(), fb.result()
    stop.set()
    rt.join()

    codes = sorted(v[0] for v in outcomes.values())
    check("one load runs (200) and the other is rejected (429)", codes == [200, 429], codes)
    for name, (s, body, secs) in outcomes.items():
        if s == 200:
            check(f"  winner created all {size}", body["created"] == size, body)
    check(f"reads during the load all succeeded ({len(read_codes)} requests)",
          read_codes and all(c == 200 for c in read_codes), sorted(set(read_codes)))

    if read_secs:
        worst = max(read_secs)
        print(f"  {DIM}read latency during the load: median {sorted(read_secs)[len(read_secs) // 2] * 1000:.0f} ms, "
              f"max {worst:.1f} s{RESET}")
        warn_if(worst > 2, f"a read stalled {worst:.1f}s while the bulk load was running "
                           f"(CPU-bound password hashing may starve the thread pool)")

    loser = next((p for n, p in (("A", pa), ("B", pb)) if outcomes.get(n, (0,))[0] == 429), None)
    if loser:
        (s, body, _, _), _ = post_file(api, loser)
        check("the rejected file goes through when retried", s == 200 and body["created"] == size, f"{s} {body}")


# --------------------------------------------------------------------------- #
def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--base-url", default=os.environ.get("E2E_BASE_URL", "http://localhost:5000"))
    p.add_argument("--api-key", default=os.environ.get("E2E_API_KEY", "dev-only-change-me"))
    p.add_argument("--batches", type=int, default=5, help="big bulk files to send (default 5)")
    p.add_argument("--batch-size", type=int, default=1000, help="users per file; max 1000 (Bulk:MaxItems)")
    p.add_argument("--files-dir", help="where to write the generated JSON files (default: a temp dir)")
    p.add_argument("--keep-files", action="store_true", help="do not delete the generated JSON files")
    p.add_argument("--keep-data", action="store_true", help="do not delete the users created by the run")
    p.add_argument("--skip-limits", action="store_true", help="skip 400/413/429 checks (e.g. non-default caps)")
    args = p.parse_args()

    api = Api(args.base_url, args.api_key)
    run = uuid.uuid4().hex[:8]
    own_dir = args.files_dir is None
    files_dir = args.files_dir or tempfile.mkdtemp(prefix="e2e-bulk-")
    os.makedirs(files_dir, exist_ok=True)
    print(f"API: {args.base_url}   run id: {run}   files: {files_dir}")

    s, _, _, _ = api.request("GET", "/health", key=None, timeout=5)
    if s != 200:
        print(f"{RED}The API does not answer on {args.base_url} (health -> {s}). Start it first.{RESET}")
        return 2

    created_users, created_counter = [], []
    started = time.perf_counter()
    try:
        test_health_and_auth(api)
        test_users(api, run, created_users)
        test_addresses_and_cascade(api, run, created_users)
        test_currencies(api, run)
        test_bulk_small(api, run, files_dir)
        test_bulk_big(api, run, files_dir, args.batches, min(args.batch_size, 1000), created_counter)
        test_bulk_no_password(api, run, files_dir)
        if not args.skip_limits:
            test_bulk_limits(api, run, files_dir)
        test_bulk_concurrency(api, run, files_dir, min(args.batch_size, 1000))
    finally:
        if not args.keep_data:
            section("Cleanup")
            for uid in created_users:
                api.request("DELETE", f"/users/{uid}")
            n = cleanup_by_prefix(api, run)
            print(f"  deleted {n + len(created_users)} users created by this run")
        if not args.keep_files and own_dir:
            for f in os.listdir(files_dir):
                os.remove(os.path.join(files_dir, f))
            os.rmdir(files_dir)

    total = results["ok"] + results["fail"]
    for w in warnings:
        print(f"{RED}Warning:{RESET} {w}")
    print(f"\n{results['ok']}/{total} checks passed in {time.perf_counter() - started:.1f}s")
    if failures:
        print(f"{RED}Failed:{RESET}")
        for f in failures:
            print(f"  - {f}")
        return 1
    print(f"{GREEN}All good.{RESET}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
