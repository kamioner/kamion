# scala podane gałęzie i pokazuje błędy (merge.sh je ukrywa)
cd /c/Users/matma/Documents/Claude/kamion
for b in "$@"; do for i in 1 2 3 4 5 6; do [ -f .git/index.lock ] || [ -f .git/MERGE_HEAD ] || break; sleep 10; done
 o=$(git merge --no-ff -q -m "merge: $b" $b 2>&1)
 if [ -f .git/MERGE_HEAD ]; then c=$(git diff --name-only --diff-filter=U)
  if [ "$c" = STATUS.md ]; then git checkout -q --ours STATUS.md; git add STATUS.md; git commit -q --no-edit 2>&1 | tail -2; elif [ -n "$c" ]; then echo "KONFLIKT $b: $(echo $c)"; git merge --abort; fi; fi
 git merge-base --is-ancestor $b HEAD && echo "$(date +%T) OK $b" || echo "$(date +%T) NIE $b: $(echo "$o" | tail -n 4 | cut -c1-300)"; done
