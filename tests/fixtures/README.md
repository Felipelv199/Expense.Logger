# Test fixtures

Put real bank statement PDFs in `tests/fixtures/private/` to run the private
smoke test locally. That folder is git-ignored and must stay that way: real
statements are never committed. When the folder is empty or missing the smoke
test is skipped.
